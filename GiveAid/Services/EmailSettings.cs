using MailKit.Security;

namespace GiveAid.Web.Services;

// Bound to the "EmailSettings" section of appsettings.json.
// Secrets must be supplied through user-secrets or environment variables,
// never committed to appsettings.json.
public class EmailSettings
{
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string SenderName { get; set; } = "Give-AID";
    public string SenderEmail { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    // Where messages from the Contact page are delivered (the admin inbox)
    public string ContactInbox { get; set; } = string.Empty;

    // No point opening an SMTP connection until all required values are present.
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SmtpHost) &&
        !string.IsNullOrWhiteSpace(SenderEmail) &&
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(Password);

    // 465 uses implicit TLS; 587 uses STARTTLS. When UseSsl is false the
    // connection is plain text (useful only for a local development SMTP server).
    public SecureSocketOptions SocketOptions =>
        !UseSsl ? SecureSocketOptions.None
        : SmtpPort == 465 ? SecureSocketOptions.SslOnConnect
        : SecureSocketOptions.StartTls;

    // Allow a single "sender" setting to double as the admin inbox.
    public string AdminInbox =>
        string.IsNullOrWhiteSpace(ContactInbox) ? SenderEmail : ContactInbox;
}
