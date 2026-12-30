using MailKit.Net.Smtp;
using MailKit.Security;
using MedicBook.Contracts.Configuration;
using MimeKit;

namespace MediBook.Worker.Email;

public record EmailContent(string ToEmail, string ToName, string Subject, string HtmlBody);

public interface IEmailSender
{
    Task SendAsync(EmailContent email, CancellationToken ct = default);
}

/// <summary>SMTP preko MailKit-a. Podaci za server iz .env (SMTP_*).</summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly string _host = EnvSettings.Get("SMTP_HOST");
    private readonly int _port = EnvSettings.GetInt("SMTP_PORT");
    private readonly string _user = EnvSettings.Get("SMTP_USER");
    private readonly string _password = EnvSettings.Get("SMTP_PASSWORD");
    private readonly string _from = EnvSettings.Get("SMTP_FROM");

    public async Task SendAsync(EmailContent email, CancellationToken ct = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("MediBook", _from));
        message.To.Add(new MailboxAddress(email.ToName, email.ToEmail));
        message.Subject = email.Subject;
        message.Body = new BodyBuilder { HtmlBody = email.HtmlBody }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_host, _port, SecureSocketOptions.StartTlsWhenAvailable, ct);
        await client.AuthenticateAsync(_user, _password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}