using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace BhuSurvey.Server.Tests;
public sealed class ProviderHandler(Func<HttpRequestMessage,Task<HttpResponseMessage>> send):HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>send(request);
}
public class PaymentAdapterTests
{
    private static IConfiguration Config()=>new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {["Payments:KeyId"]="unit-test-id",["Payments:KeySecret"]="unit-test-key",["Payments:WebhookSecret"]="unit-test-webhook"}).Build();
    private static HttpResponseMessage Json(object value)=>new(HttpStatusCode.OK) {Content=JsonContent.Create(value)};
    [Theory][InlineData("captured",0,"paid")][InlineData("authorized",0,"unverified")][InlineData("captured",50,"refunded")]
    public async Task ProviderPaymentMustBeCapturedAndNotRefunded(string status,long refund,string expected)
    {
        using var client=new HttpClient(new ProviderHandler(request=> {
            Assert.Equal("api.razorpay.com",request.RequestUri!.Host);Assert.Equal("https",request.RequestUri.Scheme);Assert.Equal("Basic",request.Headers.Authorization!.Scheme);
            return Task.FromResult(request.RequestUri.AbsolutePath.Contains("payment_links")?Json(new {reference_id="order",amount=500,amount_paid=500,currency="INR",status="paid",payments=new[]{new {payment_id="pay_test"}}}):Json(new {status,amount=500,currency="INR",amount_refunded=refund}));
        }));
        var adapter=new RazorpayPayments(client,Config());var state=await adapter.Fetch("plink_test",default);Assert.Equal(expected,state.Status);
    }
    [Fact] public async Task CheckoutUsesServerAmountAndRejectsUntrustedRedirect()
    {
        using var client=new HttpClient(new ProviderHandler(async request=> {
            using var json=JsonDocument.Parse(await request.Content!.ReadAsStringAsync());Assert.Equal(500,json.RootElement.GetProperty("amount").GetInt64());Assert.False(json.RootElement.GetProperty("accept_partial").GetBoolean());Assert.False(json.RootElement.GetProperty("notify").GetProperty("email").GetBoolean());
            return Json(new {id="plink_test",short_url="https://attacker.example/checkout"});
        }));
        var adapter=new RazorpayPayments(client,Config());await Assert.ThrowsAsync<HttpRequestException>(()=>adapter.Create(new Purchase {AmountPaise=500,Title="Test",Currency="INR"},default));
    }
}
