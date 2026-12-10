using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
public class ContactController : Controller
{
    private const string LastSentKey = "Contact.LastSentUtc";
    private const int CooldownSeconds = 60;

    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly EmailSettings _settings;
    private readonly ILogger<ContactController> _logger;

    public ContactController(AppDbContext db, IEmailService email,
        IOptions<EmailSettings> settings, ILogger<ContactController> logger)
    {
        _db = db;
        _email = email;
        _settings = settings.Value;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index() => View(new ContactViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ContactViewModel model)
    {
        // Honeypot: a real visitor never sees this field. Pretend success and do nothing.
        if (!string.IsNullOrWhiteSpace(model.Website))
        {
            TempData["Success"] = "Thank you! Your message has been sent.";
            return RedirectToAction(nameof(Index), new { area = "User" });
        }

        if (!ContactViewModel.Topics.Contains(model.Topic))
            ModelState.AddModelError(nameof(model.Topic), "Please choose a valid topic");

        if (!ModelState.IsValid)
            return View(model);

        // Limit: one message per minute per visitor (stops accidental repeats and spam)
        if (DateTime.TryParse(HttpContext.Session.GetString(LastSentKey), null,
                System.Globalization.DateTimeStyles.RoundtripKind, out var lastSent)
            && (DateTime.UtcNow - lastSent).TotalSeconds < CooldownSeconds)
        {
            ModelState.AddModelError(string.Empty,
                "You sent a message a moment ago. Please wait a minute before sending another.");
            return View(model);
        }

        // 1) Save first, so the message is never lost even if email fails.
        //    The topic is added to the subject, so no database change is needed.
        var entity = new ContactMessage
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Subject = $"[{model.Topic}] {model.Subject.Trim()}",
            Message = model.Message.Trim()
        };
        _db.ContactMessages.Add(entity);
        await _db.SaveChangesAsync();
        HttpContext.Session.SetString(LastSentKey, DateTime.UtcNow.ToString("o"));

        // 2) Turn the message into an HTML email delivered to the admin inbox.
        //    Reply-To is the visitor, so pressing Reply in the admin's mail client answers them.
        var canSend = _settings.IsConfigured && !string.IsNullOrWhiteSpace(_settings.AdminInbox);
        var notified = false;
        if (canSend)
        {
            notified = await _email.SendAsync(
                _settings.AdminInbox, _settings.SenderName,
                $"[Contact] {entity.Subject}",
                EmailTemplates.ContactNotification(
                    entity.Name, entity.Email, entity.Subject, entity.Message, entity.SentOn),
                replyTo: entity.Email);
        }
        else
        {
            _logger.LogWarning(
                "Contact message {Id} was saved but not emailed: SMTP credentials or an admin inbox are not configured.",
                entity.Id);
        }

        // 3) Send the visitor a confirmation copy (only if delivery is configured)
        var acknowledged = canSend && await _email.SendAsync(
            entity.Email, entity.Name,
            "We received your message - Give-AID",
            EmailTemplates.ContactAcknowledgement(entity.Name, entity.Subject));

        _logger.LogInformation("Contact message {Id} saved. Admin email sent: {Notified}, confirmation sent: {Ack}",
            entity.Id, notified, acknowledged);

        // Tell the visitor exactly what happened, without exposing mail-server details.
        if (notified && acknowledged)
            TempData["Success"] = "Thank you! Your message has been emailed to our team, and a confirmation is on its way to your inbox.";
        else if (notified)
            TempData["Success"] = "Thank you! Your message has been emailed to our team.";
        else if (canSend)
            TempData["Error"] = "Your message was saved, but the email could not be delivered right now. Our team will still review it.";
        else
            TempData["Success"] = "Thank you! Your message has been received. We will reply as soon as possible.";

        return RedirectToAction(nameof(Index), new { area = "User" });
    }
}