using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Android.Content;
using BhuSurvey.Contracts;

namespace BhuSurvey.Android.Services;

public sealed record LocalDownload(string Endpoint,ProductInfo Product,string Path,long DownloadedAt);
public sealed class StoreClient:IDisposable
{
    private readonly HttpClient http;
    private readonly TokenVault vault;
    private readonly SemaphoreSlim refreshGate=new(1,1);
    private readonly string downloadFolder;
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    public string Endpoint {get;}
    public bool SignedIn=>vault.Read()!=null;
    public static string ValidateEndpoint(string text)
    {
        if(!Uri.TryCreate(text.Trim(),UriKind.Absolute,out var uri)||uri.UserInfo.Length>0||uri.Query.Length>0||uri.Fragment.Length>0||uri.AbsolutePath!="/") throw new ArgumentException("Enter a server address such as https://survey.example.com, without a path, query or password.");
        bool local=false;
#if DEBUG
        local=uri.Scheme=="http"&&uri.Host=="127.0.0.1";
#endif
        if(uri.Scheme!="https"&&!local) throw new ArgumentException("The server must use HTTPS.");
        return uri.GetLeftPart(UriPartial.Authority);
    }
    public StoreClient(Context context,string endpoint)
    {
        Endpoint=ValidateEndpoint(endpoint); vault=new(context,Endpoint);
        http=new HttpClient(new HttpClientHandler {AllowAutoRedirect=false}) {BaseAddress=new Uri(Endpoint),Timeout=TimeSpan.FromSeconds(40)};
        downloadFolder=Path.Combine(context.FilesDir!.AbsolutePath,"store-downloads"); Directory.CreateDirectory(downloadFolder);
    }
    public void SaveTokens(AuthTokens tokens)=>vault.Save(tokens);
    public void ForgetTokens()=>vault.Clear();
    private async Task<bool> Refresh(CancellationToken token)
    {
        await refreshGate.WaitAsync(token);
        try {
            var saved=vault.Read(); if(saved==null) return false;
            using var response=await http.PostAsJsonAsync("/auth/refresh",new {refreshToken=saved.RefreshToken},token);
            if(response.StatusCode==HttpStatusCode.Unauthorized) { vault.Clear(); return false; }
            await Check(response,token); vault.Save((await response.Content.ReadFromJsonAsync<AuthTokens>(Json,token))!); return true;
        } finally {refreshGate.Release();}
    }
    private async Task<HttpResponseMessage> Send(HttpMethod method,string route,object? body,bool authorized,CancellationToken token,bool retry=true)
    {
        if(!route.StartsWith('/')||route.StartsWith("//")||route.Contains('\\')) throw new ArgumentException("Invalid service route.");
        using var request=new HttpRequestMessage(method,route); if(body!=null) request.Content=JsonContent.Create(body,options:Json);
        if(authorized) {var saved=vault.Read()??throw new InvalidOperationException("Sign in to use your store account."); request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",saved.AccessToken);}
        var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);
        if(response.StatusCode==HttpStatusCode.Unauthorized&&authorized&&retry) {response.Dispose(); if(await Refresh(token)) return await Send(method,route,body,authorized,token,false); throw new InvalidOperationException("Your session has expired. Sign in again.");}
        try {await Check(response,token);return response;} catch {response.Dispose();throw;}
    }
    private static async Task Check(HttpResponseMessage response,CancellationToken token)
    {
        if(response.IsSuccessStatusCode) return;
        string message=response.StatusCode switch {HttpStatusCode.Unauthorized=>"Sign-in failed. Check your email and password, and confirm your email first.",HttpStatusCode.Forbidden=>"This account does not have access to the resource.",HttpStatusCode.TooManyRequests=>"Too many attempts. Please wait a minute and retry.",HttpStatusCode.ServiceUnavailable=>"The service is not ready or is temporarily unavailable.",_=>"The server could not complete the request."};
        try {
            var body=await response.Content.ReadAsStringAsync(token); if(body.Length<16000) { using var json=JsonDocument.Parse(body); var root=json.RootElement;
                if(root.TryGetProperty("message",out var text)||root.TryGetProperty("detail",out text)) message=text.GetString()??message;
                else if(root.TryGetProperty("errors",out var errors)&&errors.ValueKind==JsonValueKind.Object) message=string.Join("\n",errors.EnumerateObject().SelectMany(p=>p.Value.EnumerateArray().Select(v=>v.GetString())));
            }
        } catch(JsonException) { }
        throw new InvalidOperationException(message.Length>1500?message[..1500]:message);
    }
    public async Task<T> Get<T>(string route,bool authorized=false,CancellationToken token=default) {using var response=await Send(HttpMethod.Get,route,null,authorized,token);return (await response.Content.ReadFromJsonAsync<T>(Json,token))??throw new IOException("The server returned no data.");}
    public async Task<T> Post<T>(string route,object? body=null,bool authorized=false,CancellationToken token=default) {using var response=await Send(HttpMethod.Post,route,body,authorized,token);return (await response.Content.ReadFromJsonAsync<T>(Json,token))??throw new IOException("The server returned no data.");}
    public async Task Post(string route,object? body=null,bool authorized=false,CancellationToken token=default) {using var response=await Send(HttpMethod.Post,route,body,authorized,token);}
    public async Task DeleteAccount(CancellationToken token=default) {using var response=await Send(HttpMethod.Delete,"/api/account",null,true,token);vault.Clear();}
    public async Task<LocalDownload> Download(ProductInfo product,IProgress<double>? progress,CancellationToken token)
    {
        if(product.Size<=0||product.Size>512L*1024*1024||!Guid.TryParseExact(product.Id,"N",out _)||product.Sha256.Length!=64||!product.Sha256.All(Uri.IsHexDigit)) throw new IOException("The resource metadata is invalid.");
        string ext=Path.GetExtension(product.FileName).ToLowerInvariant(); if(ext is not (".dwg" or ".dxf" or ".html" or ".csv")) throw new IOException("This resource format is not supported.");
        string endpointHash=Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Endpoint)))[..16];
        string path=Path.Combine(downloadFolder,endpointHash+"-"+product.Id+"-"+product.Sha256+ext),temporary=path+".partial";
        try {
            using var response=await Send(HttpMethod.Get,"/api/resources/"+product.Id+"/download",null,true,token);
            if(response.Content.Headers.ContentLength is {} length&&length!=product.Size) throw new IOException("The download size differs from the catalogue.");
            await using(var input=await response.Content.ReadAsStreamAsync(token)) await using(var output=File.Create(temporary)) {
                byte[] buffer=new byte[81920]; long total=0; int read; using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                while((read=await input.ReadAsync(buffer,token))>0) {total+=read;if(total>product.Size) throw new IOException("Download exceeded its declared size.");hash.AppendData(buffer,0,read);await output.WriteAsync(buffer.AsMemory(0,read),token);progress?.Report((double)total/product.Size);}
                if(total!=product.Size||!Convert.ToHexString(hash.GetHashAndReset()).Equals(product.Sha256,StringComparison.OrdinalIgnoreCase)) throw new IOException("Download verification failed. Please retry.");
            }
            File.Move(temporary,path,true); var download=new LocalDownload(Endpoint,product,path,DateTimeOffset.UtcNow.ToUnixTimeSeconds()); string metadata=path+".json"; await File.WriteAllTextAsync(metadata+".tmp",JsonSerializer.Serialize(download),token); File.Move(metadata+".tmp",metadata,true); return download;
        } finally {if(File.Exists(temporary)) File.Delete(temporary);}
    }
    public static LocalDownload[] Downloads(Context context)
    {
        string directory=Path.Combine(context.FilesDir!.AbsolutePath,"store-downloads"); if(!Directory.Exists(directory)) return [];
        var items=new List<LocalDownload>(); foreach(var file in Directory.EnumerateFiles(directory,"*.json")) try { var item=JsonSerializer.Deserialize<LocalDownload>(File.ReadAllText(file)); if(item!=null&&Path.GetFullPath(item.Path).StartsWith(directory+Path.DirectorySeparatorChar,StringComparison.Ordinal)&&File.Exists(item.Path)) items.Add(item); } catch(Exception ex) when(ex is JsonException or IOException) { }
        return items.OrderByDescending(d=>d.DownloadedAt).ToArray();
    }
    public void Dispose() {http.Dispose();refreshGate.Dispose();}
}
