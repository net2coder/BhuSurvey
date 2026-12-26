using System.Net;
using System.Text.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity;
using MimeKit;

namespace BhuSurvey.Server;

public interface IAccountMail:IEmailSender<IdentityUser> { bool Ready {get;} }
public sealed class AccountMail(IConfiguration config,IHostEnvironment env,StoragePaths paths):IAccountMail
{
    private bool Local=>env.IsDevelopment()&&config.GetValue("Email:LocalOutbox",true);
    public bool Ready=>Local||!string.IsNullOrWhiteSpace(config["Email:Host"])&&!string.IsNullOrWhiteSpace(config["Email:From"]);
    public Task SendConfirmationLinkAsync(IdentityUser user,string email,string confirmationLink)
    {
        var original=new Uri(WebUtility.HtmlDecode(confirmationLink));
        string link=(config["PublicUrl"]??original.GetLeftPart(UriPartial.Authority)).TrimEnd('/')+original.PathAndQuery;
        return Send(email,"Confirm your BhuSurvey email","Open this link to confirm your email: "+link);
    }
    public Task SendPasswordResetCodeAsync(IdentityUser user,string email,string resetCode)=>Send(email,"Reset your BhuSurvey password","Enter this reset code in the BhuSurvey app:\n\n"+WebUtility.HtmlDecode(resetCode)+"\n\nIf you did not request this reset, ignore this email.");
    public Task SendPasswordResetLinkAsync(IdentityUser user,string email,string resetLink)=>Send(email,"Reset your BhuSurvey password",WebUtility.HtmlDecode(resetLink));
    private async Task Send(string to,string subject,string body)
    {
        if(Local) { Directory.CreateDirectory(paths.Outbox); await File.WriteAllTextAsync(Path.Combine(paths.Outbox,Guid.NewGuid()+".json"),JsonSerializer.Serialize(new {To=to,Subject=subject,Body=body})); return; }
        if(!Ready) throw new InvalidOperationException("Email delivery is not configured.");
        var message=new MimeMessage(); message.From.Add(MailboxAddress.Parse(config["Email:From"]!)); message.To.Add(MailboxAddress.Parse(to)); message.Subject=subject; message.Body=new TextPart("plain") {Text=body};
        using var smtp=new SmtpClient(); smtp.Timeout=20000;
        await smtp.ConnectAsync(config["Email:Host"]!,config.GetValue("Email:Port",587),SecureSocketOptions.StartTls);
        if(config["Email:Username"] is {} username) await smtp.AuthenticateAsync(username,config["Email:Password"]??"");
        await smtp.SendAsync(message); await smtp.DisconnectAsync(true);
    }
}
