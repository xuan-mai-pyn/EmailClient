using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using MailKit.Security;

namespace EmailClient;

internal sealed record EmailSettings(string Sender, string Password, string Host, int Port,
    string Recipient, string Security);

internal sealed class SmtpAuthenticationException(string message, Exception? inner = null)
    : Exception(message, inner) { }

internal static class EmailSender
{
    private static readonly Regex EmailPattern = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    internal static void Validate(EmailSettings settings, string? body, bool requireRecipient = true)
    {
        if (string.IsNullOrWhiteSpace(settings.Sender) || string.IsNullOrWhiteSpace(settings.Password)
            || string.IsNullOrWhiteSpace(settings.Host)
            || (requireRecipient && string.IsNullOrWhiteSpace(settings.Recipient)))
            throw new ArgumentException("Complete the sender email, password and SMTP server"
                + (requireRecipient ? " and recipient." : "."));
        if (!EmailPattern.IsMatch(settings.Sender)
            || (requireRecipient && !EmailPattern.IsMatch(settings.Recipient)))
            throw new ArgumentException("Enter valid sender and personal recipient email addresses.");
        if (requireRecipient && string.Equals(settings.Sender, settings.Recipient, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The personal recipient must be different from the sender.");
        if (settings.Port is < 1 or > 65535)
            throw new ArgumentException("SMTP port must be a number from 1 to 65535.");
        if (body is not null && string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Email body cannot be empty.");
    }

    private static System.Net.Mail.SmtpClient CreateClient(EmailSettings settings) => new(settings.Host, settings.Port)
    {
        EnableSsl = settings.Security == "STARTTLS",
        DeliveryMethod = SmtpDeliveryMethod.Network,
        Timeout = 20000,
        Credentials = new NetworkCredential(settings.Sender, settings.Password)
    };

    internal static async Task TestConnectionAsync(EmailSettings settings, CancellationToken cancellationToken)
    {
        Validate(settings, null, requireRecipient: false);
        using var client = new MailKit.Net.Smtp.SmtpClient();
        var secureOption = settings.Security switch
        {
            "STARTTLS" => SecureSocketOptions.StartTls,
            "SSL/TLS (implicit)" => SecureSocketOptions.SslOnConnect,
            _ => SecureSocketOptions.None
        };
        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, secureOption, cancellationToken);
            await client.AuthenticateAsync(settings.Sender, settings.Password, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (MailKit.Security.AuthenticationException exception)
        {
            throw new SmtpAuthenticationException(
                "SMTP authentication failed. Check the school email and password/App Password.", exception);
        }
    }

    internal static async Task SendAsync(EmailSettings settings, string subject, string body,
        IReadOnlyList<string> filePaths, CancellationToken cancellationToken)
    {
        Validate(settings, body);
        if (settings.Security == "SSL/TLS (implicit)")
        {
            await SendWithImplicitTlsAsync(settings, subject, body, filePaths, cancellationToken);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(settings.Sender),
            Subject = subject,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(settings.Recipient));

        var plain = AlternateView.CreateAlternateViewFromString(body, Encoding.UTF8, MediaTypeNames.Text.Plain);
        var html = AlternateView.CreateAlternateViewFromString(BuildHtml(body), Encoding.UTF8, MediaTypeNames.Text.Html);
        message.AlternateViews.Add(plain);
        message.AlternateViews.Add(html);
        foreach (var path in filePaths)
        {
            if (!File.Exists(path))
                throw new ArgumentException($"Attachment does not exist: {path}");
            message.Attachments.Add(new Attachment(path));
        }

        using var client = CreateClient(settings);
        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (SmtpException exception)
        {
            throw Classify(exception);
        }
    }

    private static async Task SendWithImplicitTlsAsync(EmailSettings settings, string subject, string body,
        IReadOnlyList<string> filePaths, CancellationToken cancellationToken)
    {
        var message = new MimeKit.MimeMessage();
        message.From.Add(MimeKit.MailboxAddress.Parse(settings.Sender));
        message.To.Add(MimeKit.MailboxAddress.Parse(settings.Recipient));
        message.Subject = subject;
        var builder = new MimeKit.BodyBuilder
        {
            TextBody = body,
            HtmlBody = BuildHtml(body)
        };
        foreach (var path in filePaths)
        {
            if (!File.Exists(path))
                throw new ArgumentException($"Attachment does not exist: {path}");
            builder.Attachments.Add(path);
        }
        message.Body = builder.ToMessageBody();

        using var client = new MailKit.Net.Smtp.SmtpClient();
        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.SslOnConnect,
                cancellationToken);
            await client.AuthenticateAsync(settings.Sender, settings.Password, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (MailKit.Security.AuthenticationException exception)
        {
            throw new SmtpAuthenticationException(
                "SMTP authentication failed. Check the school email and password/App Password.", exception);
        }
        catch (MailKit.Net.Smtp.SmtpCommandException exception)
            when (exception.ErrorCode == MailKit.Net.Smtp.SmtpErrorCode.RecipientNotAccepted)
        {
            throw new ArgumentException("SMTP rejected the personal recipient email.", exception);
        }
    }

    private static SmtpException Classify(SmtpException exception)
    {
        if (exception.StatusCode == SmtpStatusCode.MailboxUnavailable
            || exception.StatusCode == SmtpStatusCode.MailboxNameNotAllowed)
            return new SmtpException("SMTP rejected the recipient. Verify the personal recipient email.", exception);
        if (exception.StatusCode == SmtpStatusCode.MustIssueStartTlsFirst)
            return new SmtpException("SMTP requires TLS. Choose STARTTLS and the school's TLS port.", exception);
        if (exception.StatusCode == SmtpStatusCode.ServiceNotAvailable
            || exception.StatusCode == SmtpStatusCode.GeneralFailure)
            return new SmtpException("SMTP server is unavailable or authentication was rejected. Check credentials and server settings.", exception);
        return exception;
    }

    private static string BuildHtml(string body)
    {
        var encoded = HtmlEncoder.Default.Encode(body).Replace("\r\n", "\n").Replace("\n", "<br>\n");
        return "<!doctype html><html><body style=\"margin:0;background:#f3f6fb;"
            + "font-family:Arial,sans-serif;color:#172b4d;padding:32px\"><main "
            + "style=\"max-width:640px;margin:auto;background:#fff;padding:32px;"
            + "border-radius:12px\"><h2 style=\"color:#1769e0\">Thông tin sinh viên</h2>"
            + $"<div style=\"font-size:15px;line-height:1.8\">{encoded}</div></main></body></html>";
    }
}
