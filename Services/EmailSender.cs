using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace MyFocus.Services;

public class SmtpOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    /// <summary>Gmail uygulama şifresi. appsettings'e DEĞİL, user-secrets'a yazılır.</summary>
    public string Password { get; set; } = string.Empty;
    public string FromName { get; set; } = "MyFocus";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrWhiteSpace(Password);
}

public interface IAppEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default);
}

public class EmailSender(IOptions<SmtpOptions> options, ILogger<EmailSender> logger) : IAppEmailSender
{
    private readonly SmtpOptions _opt = options.Value;

    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (!_opt.IsConfigured)
        {
            // Gmail ayarı yapılmadıysa maili konsola yazar; geliştirme sırasında linkleri buradan alabilirsiniz.
            logger.LogWarning("SMTP ayarlı değil, mail GÖNDERİLMEDİ. Alıcı: {To} | Konu: {Subject}\n{Body}",
                toEmail, subject, htmlBody);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_opt.FromName, _opt.UserName));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_opt.Host, _opt.Port, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(_opt.UserName, _opt.Password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);

        logger.LogInformation("Mail gönderildi: {To} | {Subject}", toEmail, subject);
    }
}
