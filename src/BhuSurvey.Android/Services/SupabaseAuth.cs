using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BhuSurvey.Contracts;

namespace BhuSurvey.Android.Services;

/// <summary>Translates the existing account UI contract to Supabase Auth.
/// Requests go directly to Auth so its rate limits and email policy remain authoritative.</summary>
internal sealed class SupabaseAuth(HttpClient http)
{
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    private async Task<HttpResponseMessage> Request(HttpMethod method,string route,object? body,string? bearer,CancellationToken token)
    {
        using var request=new HttpRequestMessage(method,"/auth/v1"+route);
        request.Headers.Add("apikey",SupabaseConnection.PublishableKey);
        if(bearer!=null)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",bearer);
        if(body!=null)request.Content=JsonContent.Create(body,options:Json);
        return await http.SendAsync(request,token);
    }
    internal static object Verification(string endpoint,string email,string value,string type)
    {
        value=value.Trim();
        if(Uri.TryCreate(value,UriKind.Absolute,out var uri))
        {
            if(!uri.GetLeftPart(UriPartial.Authority).Equals(endpoint,StringComparison.OrdinalIgnoreCase)||uri.UserInfo.Length>0||uri.AbsolutePath!="/auth/v1/verify")
                throw new ArgumentException("Use the original confirmation/reset link from your BhuSurvey email.");
            var query=uri.Query.TrimStart('?').Split('&').Select(p=>p.Split('=',2)).Where(p=>p.Length==2)
                .ToDictionary(p=>Uri.UnescapeDataString(p[0]),p=>Uri.UnescapeDataString(p[1]),StringComparer.Ordinal);
            if(!query.TryGetValue("type",out var kind)||kind!=type||!query.TryGetValue("token",out var hash)||hash.Length<16)
                throw new ArgumentException("This email link is not for the requested action.");
            return new {token_hash=hash,type};
        }
        if(value.Length is <6 or >10||!value.All(char.IsAsciiDigit))throw new ArgumentException("Enter the email code, or copy and paste the original email link before opening it.");
        return new {email,token=value,type};
    }
    private static void Password(string value)
    {
        if(value.Length<12||!value.Any(char.IsUpper)||!value.Any(char.IsLower)||!value.Any(char.IsDigit)||!value.Any(c=>!char.IsLetterOrDigit(c)))
            throw new ArgumentException("Use 12+ characters with upper/lowercase, a digit and a symbol.");
    }
    private static string Text(JsonElement b,string name)=>b.ValueKind==JsonValueKind.Object&&b.TryGetProperty(name,out var p)&&p.ValueKind==JsonValueKind.String?p.GetString()!:"";
    private static async Task<HttpResponseMessage> Tokens(HttpResponseMessage response,CancellationToken token)
    {
        if(!response.IsSuccessStatusCode)return response;
        using(response)
        {
            using var document=JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));var r=document.RootElement;
            if(!r.TryGetProperty("access_token",out var access)||!r.TryGetProperty("refresh_token",out var refresh)||!r.TryGetProperty("expires_in",out var expires))
                throw new IOException("The authentication service returned an incomplete session.");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new AuthTokens("Bearer",access.GetString()!,expires.GetInt32(),refresh.GetString()!),options:Json)};
        }
    }
    public async Task<HttpResponseMessage> Send(string route,object? body,string? bearer,CancellationToken token)
    {
        var b=JsonSerializer.SerializeToElement(body,Json);string email=Text(b,"email"),password=Text(b,"password");
        switch(route)
        {
            case "/auth/guest": return await Tokens(await Request(HttpMethod.Post,"/signup",new {data=new {}},null,token),token);
            case "/auth/login": return await Tokens(await Request(HttpMethod.Post,"/token?grant_type=password",new {email,password},null,token),token);
            case "/auth/refresh":
            {
                var response=await Request(HttpMethod.Post,"/token?grant_type=refresh_token",new {refresh_token=Text(b,"refreshToken")},null,token);
                // GoTrue uses 400 for invalid/reused refresh tokens. Let StoreClient clear its stale vault.
                if(response.StatusCode==HttpStatusCode.BadRequest)response.StatusCode=HttpStatusCode.Unauthorized;
                return await Tokens(response,token);
            }
            case "/auth/register": Password(password); return await Request(HttpMethod.Post,"/signup",new {email,password},null,token);
            case "/auth/resendConfirmationEmail": return await Request(HttpMethod.Post,"/resend",new {email,type="signup"},null,token);
            case "/auth/forgotPassword": return await Request(HttpMethod.Post,"/recover",new {email},null,token);
            case "/auth/verifyEmail":
            {
                using var verified=await Request(HttpMethod.Post,"/verify",Verification(SupabaseConnection.ProjectUrl,email,Text(b,"code"),"signup"),null,token);
                if(!verified.IsSuccessStatusCode)return await Copy(verified,token);
                // Verification can return a session. Revoke that temporary session; the UI explicitly signs in next.
                using var doc=JsonDocument.Parse(await verified.Content.ReadAsStringAsync(token));
                if(doc.RootElement.TryGetProperty("access_token",out var access))
                    return await Request(HttpMethod.Post,"/logout?scope=local",null,access.GetString(),token);
                return new(HttpStatusCode.NoContent);
            }
            case "/auth/resetPassword":
            {
                string next=Text(b,"newPassword");Password(next);
                using var verified=await Request(HttpMethod.Post,"/verify",Verification(SupabaseConnection.ProjectUrl,email,Text(b,"resetCode"),"recovery"),null,token);
                if(!verified.IsSuccessStatusCode)return await Copy(verified,token);
                using var doc=JsonDocument.Parse(await verified.Content.ReadAsStringAsync(token));string access=doc.RootElement.GetProperty("access_token").GetString()!;
                return await UpdatePassword(next,access,token);
            }
            case "/auth/manage/info":
            {
                if(string.IsNullOrEmpty(bearer))throw new InvalidOperationException("Sign in to change your password.");
                string next=Text(b,"newPassword");Password(next);
                using var current=await Request(HttpMethod.Get,"/user",null,bearer,token);
                if(!current.IsSuccessStatusCode)return await Copy(current,token);
                using var user=JsonDocument.Parse(await current.Content.ReadAsStringAsync(token));
                using var reauth=await Request(HttpMethod.Post,"/token?grant_type=password",new {email=user.RootElement.GetProperty("email").GetString(),password=Text(b,"oldPassword")},null,token);
                if(!reauth.IsSuccessStatusCode)return await Copy(reauth,token);
                using var auth=JsonDocument.Parse(await reauth.Content.ReadAsStringAsync(token));
                return await UpdatePassword(next,auth.RootElement.GetProperty("access_token").GetString()!,token);
            }
            default: throw new ArgumentException("Unsupported account operation.");
        }
    }
    private async Task<HttpResponseMessage> UpdatePassword(string password,string access,CancellationToken token)
    {
        using var updated=await Request(HttpMethod.Put,"/user",new {password},access,token);
        if(!updated.IsSuccessStatusCode)return await Copy(updated,token);
        return await Request(HttpMethod.Post,"/logout?scope=global",null,access,token);
    }
    private static async Task<HttpResponseMessage> Copy(HttpResponseMessage response,CancellationToken token)=>
        new(response.StatusCode){Content=new StringContent(await response.Content.ReadAsStringAsync(token),System.Text.Encoding.UTF8,"application/json")};
}
