using GiveAid.Web.Data;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class QueriesController : AdminBaseController
{
    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly EmailSettings _settings;

    public QueriesController(AppDbContext db, IEmailService email, IOptions<EmailSettings> settings)
    {
        _db = db;
        _email = email;
        _settings = settings.Value;
    }

    // filter: "all" (default) or "unanswered"
    public async Task<IActionResult> Index(string filter = "all")
    {
        var query = _db.UserQueries.Include(q => q.Member).AsQueryable();
        if (filter == "unanswered")
            query = query.Where(q => q.Reply == null);

        ViewBag.Filter = filter;
        return View(await query.OrderByDescending(q => q.CreatedOn).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var q = await _db.UserQueries.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == id);
        return q == null ? NotFound() : View(q);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, string replyText)
    {
        var q = await _db.UserQueries.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == id);
        if (q == null || q.Member == null)
            return NotFound();

        replyText = replyText?.Trim() ?? string.Empty;
        if (replyText.Length < 2 || replyText.Length > 2000)
        {
            TempData["Error"] = "Write a reply between 2 and 2000 characters.";
            return RedirectToAction(nameof(Details), new { area = "Admin", id });
        }

        // 1) Save the reply, so the member sees it in the Help Centre
        q.Reply = replyText;
        q.RepliedOn = DateTime.Now;
        await _db.SaveChangesAsync();

        // 2) Email the member
        var sent = await _email.SendAsync(
            q.Member.Email, q.Member.FullName,
            $"Re: {q.Subject}",
            EmailTemplates.QueryReply(q.Member.FullName, q.Subject, replyText),
            replyTo: string.IsNullOrWhiteSpace(_settings.ContactInbox) ? null : _settings.ContactInbox);

        if (sent)
            TempData["Success"] = $"Your reply was saved and emailed to {q.Member.Email}.";
        else
            TempData["Error"] = "Your reply was saved and is visible in the member's Help Centre, but the email could not be sent. Please check the email settings.";

        return RedirectToAction(nameof(Details), new { area = "Admin", id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var q = await _db.UserQueries.FindAsync(id);
        if (q == null)
            return NotFound();

        _db.UserQueries.Remove(q);
        await _db.SaveChangesAsync();

        TempData["Success"] = "The query was deleted.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }
}