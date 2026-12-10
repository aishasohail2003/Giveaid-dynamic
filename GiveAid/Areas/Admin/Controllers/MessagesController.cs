using GiveAid.Web.Data;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class MessagesController : AdminBaseController
{
    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly EmailSettings _settings;

    public MessagesController(AppDbContext db, IEmailService email, IOptions<EmailSettings> settings)
    {
        _db = db;
        _email = email;
        _settings = settings.Value;
    }

    // filter: "all" (default) or "unread"
    public async Task<IActionResult> Index(string filter = "all")
    {
        var query = _db.ContactMessages.AsQueryable();
        if (filter == "unread")
            query = query.Where(m => !m.IsRead);

        ViewBag.Filter = filter;
        return View(await query.OrderByDescending(m => m.SentOn).ToListAsync());
    }

    // Opening a message marks it as read
    public async Task<IActionResult> Details(int id)
    {
        var message = await _db.ContactMessages.FindAsync(id);
        if (message == null)
            return NotFound();

        if (!message.IsRead)
        {
            message.IsRead = true;
            await _db.SaveChangesAsync();
        }
        return View(message);
    }

    // Sends the admin's answer to the visitor by email
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, string replyText)
    {
        var message = await _db.ContactMessages.FindAsync(id);
        if (message == null)
            return NotFound();

        replyText = replyText?.Trim() ?? string.Empty;
        if (replyText.Length < 2 || replyText.Length > 2000)
        {
            TempData["Error"] = "Write a reply between 2 and 2000 characters.";
            return RedirectToAction(nameof(Details), new { area = "Admin", id });
        }

        var sent = await _email.SendAsync(
            message.Email, message.Name,
            $"Re: {message.Subject}",
            EmailTemplates.QueryReply(message.Name, message.Subject, replyText),
            replyTo: string.IsNullOrWhiteSpace(_settings.ContactInbox) ? null : _settings.ContactInbox);

        if (sent)
            TempData["Success"] = $"Your reply was emailed to {message.Email}.";
        else
            TempData["Error"] = "The reply could not be emailed. Please check the email settings and try again.";

        return RedirectToAction(nameof(Details), new { area = "Admin", id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var message = await _db.ContactMessages.FindAsync(id);
        if (message == null)
            return NotFound();

        _db.ContactMessages.Remove(message);
        await _db.SaveChangesAsync();

        TempData["Success"] = "The message was deleted.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }
}