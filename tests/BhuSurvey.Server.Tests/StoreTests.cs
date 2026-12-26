using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using BhuSurvey.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BhuSurvey.Server.Tests;

public sealed class TestPayments:IPayments
{
    public bool Ready {get;set;}=true;
    public int Creates;
    public Dictionary<string,PaymentState> States {get;}=[];
    public Task<HostedPayment> Create(Purchase order,CancellationToken token) { Creates++; string id="plink_"+order.Id; States[id]=new(order.Id,order.AmountPaise,order.Currency,"created"); return Task.FromResult(new HostedPayment(id,"https://rzp.io/test-only")); }
    public Task<PaymentState> Fetch(string id,CancellationToken token)=>Task.FromResult(States[id]);
    public bool VerifyWebhook(byte[] body,string signature)=>false;
}
public sealed class TestMail:IAccountMail
{
    public bool Ready=>true;
    public Dictionary<string,string> Confirmations {get;}=[];
    public Dictionary<string,string> Resets {get;}=[];
    public Task SendConfirmationLinkAsync(IdentityUser user,string email,string link) {Confirmations[email]=WebUtility.HtmlDecode(link);return Task.CompletedTask;}
    public Task SendPasswordResetCodeAsync(IdentityUser user,string email,string code) {Resets[email]=WebUtility.HtmlDecode(code);return Task.CompletedTask;}
    public Task SendPasswordResetLinkAsync(IdentityUser user,string email,string link)=>Task.CompletedTask;
}
public sealed class StoreHost:WebApplicationFactory<Program>
{
    public string DirectoryPath {get;}=Path.Combine(Path.GetTempPath(),"bhusurvey-store-tests-"+Guid.NewGuid());
    public TestPayments Payments {get;}=new();
    public TestMail Mail {get;}=new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); builder.UseContentRoot(Path.GetFullPath("../../../../../server/BhuSurvey.Server",AppContext.BaseDirectory));
        builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?> {["Storage:Root"]=DirectoryPath,["AllowedHosts"]="localhost"}));
        builder.ConfigureServices(s=> { s.RemoveAll<IPayments>(); s.AddSingleton<IPayments>(Payments); s.RemoveAll<IAccountMail>(); s.AddSingleton<IAccountMail>(Mail); });
    }
    public HttpClient Client()=>CreateClient(new WebApplicationFactoryClientOptions {AllowAutoRedirect=false});
    public async Task<HttpClient> Account(string email)
    {
        var client=Client(); var register=await client.PostAsJsonAsync("/auth/register",new PasswordRequest(email,"Test-password-123!")); register.EnsureSuccessStatusCode();
        var link=new Uri(Mail.Confirmations[email]); (await client.GetAsync(link.PathAndQuery)).EnsureSuccessStatusCode();
        var login=await client.PostAsJsonAsync("/auth/login",new PasswordRequest(email,"Test-password-123!")); login.EnsureSuccessStatusCode();
        var tokens=(await login.Content.ReadFromJsonAsync<AuthTokens>())!; client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",tokens.AccessToken); return client;
    }
    public async Task<Product> Product(long price=500)
    {
        using var scope=Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<StoreDb>(); var paths=scope.ServiceProvider.GetRequiredService<StoragePaths>();
        byte[] bytes=Encoding.UTF8.GetBytes("0\nSECTION\n2\nENTITIES\n0\nENDSEC\n0\nEOF\n"); var p=new Product {Title="Test fixture only",PricePaise=price,Published=true,FileName="fixture.dxf",StorageName=Guid.NewGuid()+".dxf",Sha256=Convert.ToHexString(SHA256.HashData(bytes)),Size=bytes.Length};
        await File.WriteAllBytesAsync(paths.Resource(p.StorageName),bytes); db.Products.Add(p); await db.SaveChangesAsync(); return p;
    }
    protected override void Dispose(bool disposing) {base.Dispose(disposing); Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); if(Directory.Exists(DirectoryPath)) Directory.Delete(DirectoryPath,true);}
}
public class StoreTests
{
    [Fact] public async Task EmailMustBeVerifiedAndLogoutRevokesExistingAccess()
    {
        using var host=new StoreHost(); using var client=host.Client(); string email="verify@example.test";
        (await client.PostAsJsonAsync("/auth/register",new PasswordRequest(email,"Test-password-123!"))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.PostAsJsonAsync("/auth/login",new PasswordRequest(email,"Test-password-123!"))).StatusCode);
        var link=new Uri(host.Mail.Confirmations[email]); (await client.GetAsync(link.PathAndQuery)).EnsureSuccessStatusCode();
        var login=await client.PostAsJsonAsync("/auth/login",new PasswordRequest(email,"Test-password-123!")); login.EnsureSuccessStatusCode();
        var token=(await login.Content.ReadFromJsonAsync<AuthTokens>())!; client.DefaultRequestHeaders.Authorization=new("Bearer",token.AccessToken);
        (await client.GetAsync("/api/me")).EnsureSuccessStatusCode(); (await client.PostAsync("/api/logout",null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.PostAsJsonAsync("/auth/refresh",new {refreshToken=token.RefreshToken})).StatusCode);
    }
    [Fact] public async Task PaidAccessRequiresMatchingServerVerificationAndIsUserBound()
    {
        using var host=new StoreHost(); using var alice=await host.Account("alice@example.test"); using var bob=await host.Account("bob@example.test"); var product=await host.Product();
        var request=new CreateOrder(product.Id,Guid.NewGuid().ToString()); var response=await alice.PostAsJsonAsync("/api/orders",request); response.EnsureSuccessStatusCode(); var order=(await response.Content.ReadFromJsonAsync<OrderInfo>())!;
        var repeated=await alice.PostAsJsonAsync("/api/orders",request); Assert.Equal(order.Id,(await repeated.Content.ReadFromJsonAsync<OrderInfo>())!.Id); Assert.Equal(1,host.Payments.Creates);
        Assert.Equal(HttpStatusCode.Forbidden,(await alice.GetAsync($"/api/resources/{product.Id}/download")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await bob.PostAsync($"/api/orders/{order.Id}/refresh",null)).StatusCode);
        string provider="plink_"+order.Id; host.Payments.States[provider]=new(order.Id,1,"INR","paid"); Assert.Equal(HttpStatusCode.ServiceUnavailable,(await alice.PostAsync($"/api/orders/{order.Id}/refresh",null)).StatusCode);
        host.Payments.States[provider]=new(order.Id,500,"INR","paid"); (await alice.PostAsync($"/api/orders/{order.Id}/refresh",null)).EnsureSuccessStatusCode();
        var download=await alice.GetAsync($"/api/resources/{product.Id}/download"); download.EnsureSuccessStatusCode(); Assert.Equal(product.Sha256,Convert.ToHexString(SHA256.HashData(await download.Content.ReadAsByteArrayAsync())));
        Assert.Equal(HttpStatusCode.Forbidden,(await bob.GetAsync($"/api/resources/{product.Id}/download")).StatusCode);
        (await alice.PostAsync($"/api/orders/{order.Id}/refresh",null)).EnsureSuccessStatusCode(); Assert.Single((await alice.GetFromJsonAsync<NoticeInfo[]>("/api/notifications"))!);
        host.Payments.States[provider]=new(order.Id,500,"INR","refunded"); Assert.Equal(HttpStatusCode.Forbidden,(await alice.GetAsync($"/api/resources/{product.Id}/download")).StatusCode);
    }
    [Fact] public async Task EmptyCatalogueAndMissingPaymentConfigurationAreHonest()
    {
        using var host=new StoreHost(); using var client=await host.Account("offline@example.test"); Assert.Empty((await client.GetFromJsonAsync<ProductInfo[]>("/api/catalogue"))!);
        host.Payments.Ready=false; var product=await host.Product(); Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.PostAsJsonAsync("/api/orders",new CreateOrder(product.Id,Guid.NewGuid().ToString()))).StatusCode);
        using var anonymous=host.Client(); Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync($"/api/resources/{product.Id}/download")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.PostAsync("/webhooks/razorpay",new StringContent("{}"))).StatusCode);
    }
    [Fact] public async Task PasswordResetInvalidatesOldPasswordAndTokens()
    {
        using var host=new StoreHost(); using var client=await host.Account("reset@example.test");
        (await client.PostAsJsonAsync("/auth/forgotPassword",new EmailRequest("reset@example.test"))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/auth/resetPassword",new ResetRequest("reset@example.test",host.Mail.Resets["reset@example.test"],"New-password-456!"))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization=null; Assert.Equal(HttpStatusCode.Unauthorized,(await client.PostAsJsonAsync("/auth/login",new PasswordRequest("reset@example.test","Test-password-123!"))).StatusCode);
        (await client.PostAsJsonAsync("/auth/login",new PasswordRequest("reset@example.test","New-password-456!"))).EnsureSuccessStatusCode();
    }
    [Fact] public void WebhookSignatureUsesExactBytesAndConstantTimeComparison()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {["Payments:KeyId"]="test",["Payments:KeySecret"]="test",["Payments:WebhookSecret"]="unit-test-secret"}).Build();
        using var http=new HttpClient(); var gateway=new RazorpayPayments(http,config); byte[] data=Encoding.UTF8.GetBytes("{\"event\":\"payment_link.paid\"}");
        string signature=Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("unit-test-secret"),data)); Assert.True(gateway.VerifyWebhook(data,signature)); Assert.False(gateway.VerifyWebhook(Encoding.UTF8.GetBytes("{}"),signature)); Assert.False(gateway.VerifyWebhook(data,"invalid"));
    }
    [Fact] public async Task ActivePlanGrantsOnlyItsListedResourcesUntilExpiry()
    {
        using var host=new StoreHost();using var client=await host.Account("plan@example.test");var included=await host.Product();var other=await host.Product();
        var plan=new Product {Title="Test resource bundle",Category="plan",PlanDays=30,PricePaise=0,Published=true,IncludedProductsJson=System.Text.Json.JsonSerializer.Serialize(new[]{included.Id})};
        using(var scope=host.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<StoreDb>();db.Products.Add(plan);await db.SaveChangesAsync();}
        var contents=(await client.GetFromJsonAsync<ProductInfo[]>($"/api/products/{plan.Id}/contents"))!;
        Assert.Equal(included.Id,Assert.Single(contents).Id);Assert.Equal(included.Title,contents[0].Title);
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"/api/products/{other.Id}/contents")).StatusCode);
        var response=await client.PostAsJsonAsync("/api/orders",new CreateOrder(plan.Id,Guid.NewGuid().ToString()));response.EnsureSuccessStatusCode();var order=(await response.Content.ReadFromJsonAsync<OrderInfo>())!;
        var account=(await client.GetFromJsonAsync<AccountInfo>("/api/me"))!;Assert.Contains(account.Resources,r=>r.Product.Id==included.Id);Assert.DoesNotContain(account.Resources,r=>r.Product.Id==other.Id);
        (await client.GetAsync($"/api/resources/{included.Id}/download")).EnsureSuccessStatusCode();Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync($"/api/resources/{other.Id}/download")).StatusCode);
        using(var scope=host.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<StoreDb>();var row=await db.Purchases.FindAsync(order.Id);row!.ExpiresAt=1;await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync($"/api/resources/{included.Id}/download")).StatusCode);
    }
}
