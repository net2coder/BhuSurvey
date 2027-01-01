using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BhuSurvey.Android.Services;
using BhuSurvey.Contracts;

namespace BhuSurvey.Tests;

public class SupabaseTests
{
    private sealed class Handler(Func<HttpRequestMessage,Task<HttpResponseMessage>> respond):HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>respond(request); }
    private static HttpResponseMessage Result(object body)=>new(HttpStatusCode.OK){Content=JsonContent.Create(body)};
    [Fact] public async Task GuestSignupAcceptsNullBodyWithoutEmailOrPassword()
    {
        using var http=new HttpClient(new Handler(async r=>{
            Assert.Equal("/auth/v1/signup",r.RequestUri!.AbsolutePath);Assert.Null(r.Headers.Authorization);
            using var json=JsonDocument.Parse(await r.Content!.ReadAsStringAsync());Assert.False(json.RootElement.TryGetProperty("email",out _));Assert.False(json.RootElement.TryGetProperty("password",out _));
            return Result(new {access_token="guest",refresh_token="refresh",expires_in=3600});
        })){BaseAddress=new(SupabaseConnection.ProjectUrl)};
        using var response=await new SupabaseAuth(http).Send("/auth/guest",null,null,default);
        Assert.Equal("guest",(await response.Content.ReadFromJsonAsync<AuthTokens>())!.AccessToken);
    }
    [Fact] public async Task LoginMapsRealSupabaseSessionAndOnlyUsesPublishableKey()
    {
        using var http=new HttpClient(new Handler(async request=> {
            Assert.Equal("/auth/v1/token?grant_type=password",request.RequestUri!.PathAndQuery);
            Assert.Null(request.Headers.Authorization);Assert.Equal(SupabaseConnection.PublishableKey,request.Headers.GetValues("apikey").Single());
            using var json=JsonDocument.Parse(await request.Content!.ReadAsStringAsync());Assert.Equal("survey@test.invalid",json.RootElement.GetProperty("email").GetString());
            return Result(new {access_token="access",refresh_token="refresh",expires_in=3600,token_type="bearer"});
        })){BaseAddress=new(SupabaseConnection.ProjectUrl)};
        using var response=await new SupabaseAuth(http).Send("/auth/login",new PasswordRequest("survey@test.invalid","test"),null,default);
        var tokens=await response.Content.ReadFromJsonAsync<AuthTokens>();Assert.Equal("access",tokens!.AccessToken);Assert.Equal("refresh",tokens.RefreshToken);Assert.Equal(3600,tokens.ExpiresIn);
    }
    [Fact] public async Task RefreshUsesSupabaseFieldNames()
    {
        using var http=new HttpClient(new Handler(async r=> {
            Assert.Equal("?grant_type=refresh_token",r.RequestUri!.Query);
            using var json=JsonDocument.Parse(await r.Content!.ReadAsStringAsync());Assert.Equal("old",json.RootElement.GetProperty("refresh_token").GetString());
            return Result(new {access_token="new",refresh_token="rotated",expires_in=100});
        })){BaseAddress=new(SupabaseConnection.ProjectUrl)};
        using var response=await new SupabaseAuth(http).Send("/auth/refresh",new {refreshToken="old"},null,default);
        Assert.Equal("rotated",(await response.Content.ReadFromJsonAsync<AuthTokens>())!.RefreshToken);
    }
    [Fact] public async Task ResetVerifiesRecoveryBeforeUpdatingPasswordAndRevokesSessions()
    {
        var routes=new List<string>();
        using var http=new HttpClient(new Handler(async r=> {
            routes.Add(r.RequestUri!.PathAndQuery);
            if(routes.Count==1){using var json=JsonDocument.Parse(await r.Content!.ReadAsStringAsync());Assert.Equal("recovery",json.RootElement.GetProperty("type").GetString());return Result(new {access_token="recovery-session"});}
            Assert.Equal("recovery-session",r.Headers.Authorization!.Parameter);
            if(routes.Count==2){Assert.Equal(HttpMethod.Put,r.Method);using var json=JsonDocument.Parse(await r.Content!.ReadAsStringAsync());Assert.Equal("NewPassword123!",json.RootElement.GetProperty("password").GetString());}
            return new(HttpStatusCode.NoContent);
        })){BaseAddress=new(SupabaseConnection.ProjectUrl)};
        using var response=await new SupabaseAuth(http).Send("/auth/resetPassword",new ResetRequest("survey@test.invalid","123456","NewPassword123!"),null,default);
        Assert.Equal(new[]{"/auth/v1/verify","/auth/v1/user","/auth/v1/logout?scope=global"},routes);Assert.True(response.IsSuccessStatusCode);
    }
    [Fact] public async Task InvalidRefreshTellsTheClientToForgetTheExpiredSession()
    {
        using var http=new HttpClient(new Handler(_=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest){Content=JsonContent.Create(new {error_code="refresh_token_not_found"})}))){BaseAddress=new(SupabaseConnection.ProjectUrl)};
        using var response=await new SupabaseAuth(http).Send("/auth/refresh",new {refreshToken="expired"},null,default);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Fact] public async Task PasswordChangeRequiresReauthenticationAndDoesNotUpdateAfterWrongPassword()
    {
        int calls=0;
        using var http=new HttpClient(new Handler(async r=> {
            calls++;
            if(calls==1){Assert.Equal("/auth/v1/user",r.RequestUri!.AbsolutePath);return Result(new {email="survey@test.invalid"});}
            Assert.Equal("/auth/v1/token?grant_type=password",r.RequestUri!.PathAndQuery);
            using var json=JsonDocument.Parse(await r.Content!.ReadAsStringAsync());Assert.Equal("wrong",json.RootElement.GetProperty("password").GetString());
            return new(HttpStatusCode.BadRequest){Content=JsonContent.Create(new {msg="Invalid login credentials"})};
        })){BaseAddress=new(SupabaseConnection.ProjectUrl)};
        using var response=await new SupabaseAuth(http).Send("/auth/manage/info",new {oldPassword="wrong",newPassword="NewPassword123!"},"existing",default);
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);Assert.Equal(2,calls);
    }
    [Theory]
    [InlineData("https://evil.example/auth/v1/verify?token=0123456789abcdef&type=recovery")]
    [InlineData("https://pkstbcehcvblposryejg.supabase.co/auth/v1/verify?token=0123456789abcdef&type=signup")]
    [InlineData("123")]
    public void RecoveryRejectsWrongProjectWrongPurposeAndInvalidCodes(string value)=>
        Assert.Throws<ArgumentException>(()=>SupabaseAuth.Verification(SupabaseConnection.ProjectUrl,"user@test.invalid",value,"recovery"));
    [Fact] public void OriginalRecoveryLinksUseTokenHashWithoutVisitingTheLink()
    {
        var value=SupabaseAuth.Verification(SupabaseConnection.ProjectUrl,"user@test.invalid",SupabaseConnection.ProjectUrl+"/auth/v1/verify?token=0123456789abcdef&type=recovery","recovery");
        var json=JsonSerializer.SerializeToElement(value);Assert.Equal("0123456789abcdef",json.GetProperty("token_hash").GetString());Assert.False(json.TryGetProperty("email",out _));
    }
    [Theory]
    [InlineData("https://evil.example/storage/v1/object/sign/bhusurvey-resources/a.dwg")]
    [InlineData("https://pkstbcehcvblposryejg.supabase.co.evil.example/storage/v1/object/sign/bhusurvey-resources/a.dwg")]
    [InlineData("https://pkstbcehcvblposryejg.supabase.co/rest/v1/bhusurvey_orders")]
    public void DownloadsNeverForwardToUntrustedOrNonStorageAddresses(string url)=>Assert.False(SupabaseConnection.IsDownloadRedirect(SupabaseConnection.ProjectUrl,new(url)));
    [Fact] public void SupabaseRoutingDoesNotChangeCustomServiceRoutes()
    {
        Assert.Equal("/api/me",SupabaseConnection.ServiceRoute("https://custom.example","/api/me"));
        Assert.Equal("/functions/v1/bhusurvey-api/api/me",SupabaseConnection.ServiceRoute(SupabaseConnection.ProjectUrl,"/api/me"));
        Assert.True(SupabaseConnection.IsDownloadRedirect(SupabaseConnection.ProjectUrl,new(SupabaseConnection.ProjectUrl+"/storage/v1/object/sign/bhusurvey-resources/test.dwg?token=signed")));
    }
}
