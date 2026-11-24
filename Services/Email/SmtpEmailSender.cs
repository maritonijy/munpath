using MailKit;
using MailKit.Security;
using MimeKit;

namespace MunPath.Services.Email;

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        
        var port = configuration.GetValue<int?>("EmailSettings:Port")
            ?? throw new InvalidOperationException("EmailSettings:Port is missing.");
        var email = configuration["EmailSettings:Email"]
            ?? throw new InvalidOperationException("EmailSettings:Email is missing.");
        var password = configuration["EmailSettings:AppPassword"]
            ?? throw new InvalidOperationException("EmailSettings:AppPassword is missing.");
        var host = configuration["EmailSettings:Host"]
            ?? throw new InvalidOperationException("EmailSettings:Host is missing.");
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("MunPath", email));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var smtp = new MailKit.Net.Smtp.SmtpClient();
        await smtp.ConnectAsync(host, port, SecureSocketOptions.StartTls, cancellationToken);
        await smtp.AuthenticateAsync(email, password, cancellationToken);
        await smtp.SendAsync(message, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);
    }

}
