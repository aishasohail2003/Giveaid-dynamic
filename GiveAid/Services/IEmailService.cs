namespace GiveAid.Web.Services;

public interface IEmailService
{
    // Sends an HTML email. Returns true on success, false if sending failed.
    Task<bool> SendAsync(string toEmail, string toName, string subject, string htmlBody, string? replyTo = null);
}