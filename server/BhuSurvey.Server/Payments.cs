using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BhuSurvey.Server;

public sealed record HostedPayment(string Id,string Url);
public sealed record PaymentState(string Reference,long Amount,string Currency,string Status);
public interface IPayments
{
    bool Ready {get;}
    Task<HostedPayment> Create(Purchase order,CancellationToken token);
    Task<PaymentState> Fetch(string id,CancellationToken token);
    bool VerifyWebhook(byte[] body,string signature);
}
public sealed class RazorpayPayments(HttpClient http,IConfiguration config):IPayments
{
    public bool Ready=>!string.IsNullOrEmpty(config["Payments:KeyId"])&&!string.IsNullOrEmpty(config["Payments:KeySecret"])&&!string.IsNullOrEmpty(config["Payments:WebhookSecret"]);
    private HttpRequestMessage Request(HttpMethod method,string path)
    {
        if(!Ready) throw new InvalidOperationException("Payments are not configured.");
        var request=new HttpRequestMessage(method,"https://api.razorpay.com/v1/"+path);
        request.Headers.Authorization=new AuthenticationHeaderValue("Basic",Convert.ToBase64String(Encoding.UTF8.GetBytes(config["Payments:KeyId"]+":"+config["Payments:KeySecret"]))); return request;
    }
    private async Task<JsonDocument> Send(HttpRequestMessage request,CancellationToken token)
    {
        using(request) using(var response=await http.SendAsync(request,token)) {
            if(!response.IsSuccessStatusCode) throw new HttpRequestException("Payment provider could not complete the request. Try refreshing the order later.");
            return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(token),cancellationToken:token);
        }
    }
    public async Task<HostedPayment> Create(Purchase order,CancellationToken token)
    {
        var request=Request(HttpMethod.Post,"payment_links");
        request.Content=JsonContent.Create(new {amount=order.AmountPaise,currency=order.Currency,accept_partial=false,reference_id=order.Id,description=order.Title,expire_by=DateTimeOffset.UtcNow.AddHours(24).ToUnixTimeSeconds(),notify=new {sms=false,email=false},reminder_enable=false});
        using var json=await Send(request,token); var p=json.RootElement;
        string id=p.GetProperty("id").GetString()!,url=p.GetProperty("short_url").GetString()!;
        if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!(uri.Host=="rzp.io"||uri.Host=="razorpay.com"||uri.Host.EndsWith(".razorpay.com",StringComparison.OrdinalIgnoreCase))) throw new HttpRequestException("The payment provider returned an invalid checkout URL.");
        return new(id,url);
    }
    public async Task<PaymentState> Fetch(string id,CancellationToken token)
    {
        using var json=await Send(Request(HttpMethod.Get,"payment_links/"+Uri.EscapeDataString(id)),token); var p=json.RootElement;
        string state=p.GetProperty("status").GetString()??"unknown"; long amount=p.GetProperty("amount").GetInt64();
        if(state=="paid") {
            if(p.GetProperty("amount_paid").GetInt64()!=amount) state="unverified";
            else if(p.TryGetProperty("payments",out var payments)&&payments.GetArrayLength()==1&&payments[0].TryGetProperty("payment_id",out var paymentId)) {
                using var payment=await Send(Request(HttpMethod.Get,"payments/"+Uri.EscapeDataString(paymentId.GetString()!)),token); var detail=payment.RootElement;
                if(detail.GetProperty("amount_refunded").GetInt64()>0) state="refunded";
                else if(detail.GetProperty("status").GetString()!="captured"||detail.GetProperty("amount").GetInt64()!=amount||detail.GetProperty("currency").GetString()!=p.GetProperty("currency").GetString()) state="unverified";
            } else state="unverified";
        }
        return new(p.GetProperty("reference_id").GetString()!,amount,p.GetProperty("currency").GetString()!,state);
    }
    public bool VerifyWebhook(byte[] body,string signature)
    {
        if(!Ready||signature.Length!=64) return false;
        try { byte[] expected=HMACSHA256.HashData(Encoding.UTF8.GetBytes(config["Payments:WebhookSecret"]!),body); return CryptographicOperations.FixedTimeEquals(expected,Convert.FromHexString(signature)); }
        catch(FormatException) { return false; }
    }
}
