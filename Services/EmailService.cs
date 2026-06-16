using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Microsoft.Extensions.Options;

namespace Mayday.Services;

public class SmtpEmailOptions
{
    public bool Enabled { get; set; } = true;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = "Mayday";
    public string? ReplyToEmail { get; set; }
    public string? ReplyToName { get; set; }
}

public sealed record EmailSendRequest(
    string ToEmail,
    string? ToName,
    string Subject,
    string HtmlBody,
    string TextBody);

public sealed record EmailSendResult(bool Sent, bool Attempted, string Message)
{
    public static EmailSendResult Success() => new(true, true, "Email wysłany.");
    public static EmailSendResult Skipped(string message) => new(false, false, message);
    public static EmailSendResult Failed(string message) => new(false, true, message);
}

public sealed record CustomerPasswordResetResult(string GeneratedPassword, EmailSendResult EmailResult, string Message);

public class EmailService(IOptions<SmtpEmailOptions> options, ILogger<EmailService> logger)
{
    private readonly SmtpEmailOptions _options = options.Value;

    public async Task<EmailSendResult> SendAsync(EmailSendRequest request)
    {
        var configurationError = GetConfigurationError();
        if (configurationError is not null)
        {
            return EmailSendResult.Skipped(configurationError);
        }

        if (string.IsNullOrWhiteSpace(request.ToEmail))
        {
            return EmailSendResult.Skipped("Klient nie ma ustawionego adresu email.");
        }

        try
        {
            using var message = new MailMessage
            {
                From = CreateAddress(_options.SenderEmail, _options.SenderName),
                Subject = request.Subject,
                Body = request.HtmlBody,
                IsBodyHtml = true,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };

            message.To.Add(CreateAddress(request.ToEmail, request.ToName));

            if (!string.IsNullOrWhiteSpace(_options.ReplyToEmail))
            {
                message.ReplyToList.Add(CreateAddress(_options.ReplyToEmail, _options.ReplyToName));
            }

            var plainTextView = AlternateView.CreateAlternateViewFromString(
                request.TextBody,
                Encoding.UTF8,
                MediaTypeNames.Text.Plain);

            message.AlternateViews.Add(plainTextView);

            using var smtp = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_options.UserName, _options.Password)
            };

            await smtp.SendMailAsync(message);
            return EmailSendResult.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to {Recipient}", request.ToEmail);
            return EmailSendResult.Failed($"Nie udało się wysłać emaila: {ex.Message}");
        }
    }

    private string? GetConfigurationError()
    {
        if (!_options.Enabled)
        {
            return "Wysyłka email jest wyłączona w konfiguracji.";
        }

        if (string.IsNullOrWhiteSpace(_options.Host))
        {
            return "Brak konfiguracji SMTP: Host.";
        }

        if (string.IsNullOrWhiteSpace(_options.UserName))
        {
            return "Brak konfiguracji SMTP: UserName.";
        }

        if (string.IsNullOrWhiteSpace(_options.Password))
        {
            return "Brak konfiguracji SMTP: Password.";
        }

        if (string.IsNullOrWhiteSpace(_options.SenderEmail))
        {
            return "Brak konfiguracji SMTP: SenderEmail.";
        }

        return null;
    }

    private static MailAddress CreateAddress(string email, string? name)
    {
        return string.IsNullOrWhiteSpace(name)
            ? new MailAddress(email.Trim())
            : new MailAddress(email.Trim(), name.Trim(), Encoding.UTF8);
    }
}
