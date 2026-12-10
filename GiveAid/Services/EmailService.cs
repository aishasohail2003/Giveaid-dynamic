using MailKit;
using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Services;

// Delivers HTML email through an SMTP server using MailKit.
public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<bool> SendAsync(string toEmail, string toName, string subject,
        string htmlBody, string? replyTo = null)
    {
        if (!_settings.IsConfigured)
        {
            _logger.LogWarning(
                "Email not sent to {Recipient}: SMTP settings are incomplete. " +
                "Set EmailSettings:SenderEmail, :Username and :Password through user-secrets or environment variables.",
                toEmail);
            return false;
        }

        try
        {
            var senderEmail = _settings.SenderEmail.Trim();
            var username = _settings.Username.Trim();
            var password = _settings.Password.Trim();

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.SenderName, senderEmail));
            message.To.Add(new MailboxAddress(toName, toEmail));
            message.Subject = subject;

            // "Reply" in the admin's mail client goes straight to the visitor.
            if (!string.IsNullOrWhiteSpace(replyTo))
                message.ReplyTo.Add(MailboxAddress.Parse(replyTo));

            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient { Timeout = 15000 };
            await client.ConnectAsync(_settings.SmtpHost.Trim(), _settings.SmtpPort, _settings.SocketOptions);
            await client.AuthenticateAsync(username, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            _logger.LogInformation("Email sent to {Recipient} (subject: {Subject})", toEmail, subject);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Recipient} via {SmtpHost}:{SmtpPort}",
                toEmail, _settings.SmtpHost, _settings.SmtpPort);
            return false;
        }
    }
}
