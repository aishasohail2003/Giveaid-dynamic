using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

// Admin reviews NGO registration requests. Only an approved request becomes a real Ngo.
public class NgoRequestsController : AdminBaseController
{
    private readonly AppDbContext _db;
    private readonly IEmailService _email;

    public NgoRequestsController(AppDbContext db, IEmailService email)
    {
        _db = db;
        _email = email;
    }

    // status: Pending (default), Approved, Rejected or All
    public async Task<IActionResult> Index(string status = NgoApplication.Pending)
    {
        if (status != "All" && status != NgoApplication.Approved && status != NgoApplication.Rejected)
            status = NgoApplication.Pending;

        var query = _db.NgoApplications.AsQueryable();
        if (status != "All")
            query = query.Where(a => a.Status == status);

        // Pending: oldest first, so nobody waits longer than the others. Other tabs: newest first.
        query = status == NgoApplication.Pending
            ? query.OrderBy(a => a.SubmittedOn)
            : query.OrderByDescending(a => a.SubmittedOn);

        return View(new NgoRequestListViewModel
        {
            Items = await query.ToListAsync(),
            Status = status,
            PendingCount = await _db.NgoApplications.CountAsync(a => a.Status == NgoApplication.Pending),
            ApprovedCount = await _db.NgoApplications.CountAsync(a => a.Status == NgoApplication.Approved),
            RejectedCount = await _db.NgoApplications.CountAsync(a => a.Status == NgoApplication.Rejected)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var application = await _db.NgoApplications.FindAsync(id);
        if (application == null)
            return NotFound();

        ViewBag.CityInList = await _db.Cities.AnyAsync(c => c.Name.ToLower() == application.City.ToLower());
        return View(application);
    }

    // ---------- Approve ----------

    // Creates the real Ngo record, so the NGO now appears on the website and in the counts
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var application = await _db.NgoApplications.FindAsync(id);
        if (application == null)
            return NotFound();

        // A request can be decided only once (also stops a double click from adding the NGO twice)
        if (application.Status != NgoApplication.Pending)
        {
            TempData["Error"] = "This request has already been decided.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (await _db.Ngos.AnyAsync(n => n.Name == application.OrganizationName))
        {
            TempData["Error"] = $"An NGO named \"{application.OrganizationName}\" already exists, so this request was not approved. Reject it or delete it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var ngo = new Ngo
        {
            Name = application.OrganizationName,
            Description = application.Description,
            Address = application.Address,
            City = application.City,
            ContactEmail = application.Email,
            Phone = application.Phone,
            Website = application.Website,
            AddedOn = DateTime.Now
        };
        _db.Ngos.Add(ngo);

        application.Status = NgoApplication.Approved;
        application.ReviewedOn = DateTime.Now;
        application.ReviewedBy = User.Identity?.Name;
        application.RejectionReason = null;
        await _db.SaveChangesAsync();   // the Ngo and the new status are saved together

        application.ApprovedNgoId = ngo.Id;
        await _db.SaveChangesAsync();

        // Tell the NGO (a mail failure does not undo the approval)
        var partnersUrl = Url.Action("Index", "Partners", new { area = "User" }, Request.Scheme) ?? "/";
        var sent = await _email.SendAsync(
            application.Email, application.ContactPerson,
            "Your NGO has been approved - Give-AID",
            EmailTemplates.NgoApproved(application.ContactPerson, application.OrganizationName, partnersUrl));

        TempData["Success"] = sent
            ? $"\"{application.OrganizationName}\" was approved and is now listed. A confirmation was emailed to {application.Email}."
            : $"\"{application.OrganizationName}\" was approved and is now listed, but the email to {application.Email} could not be sent. Please contact them yourself.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Reject ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var application = await _db.NgoApplications.FindAsync(id);
        if (application == null)
            return NotFound();

        if (application.Status != NgoApplication.Pending)
        {
            TempData["Error"] = "This request has already been decided.";
            return RedirectToAction(nameof(Details), new { id });
        }

        reason = reason?.Trim() ?? string.Empty;
        if (reason.Length < 5 || reason.Length > 500)
        {
            TempData["Error"] = "Write a reason between 5 and 500 characters. It is emailed to the NGO.";
            return RedirectToAction(nameof(Details), new { id });
        }

        application.Status = NgoApplication.Rejected;
        application.RejectionReason = reason;
        application.ReviewedOn = DateTime.Now;
        application.ReviewedBy = User.Identity?.Name;
        await _db.SaveChangesAsync();

        var sent = await _email.SendAsync(
            application.Email, application.ContactPerson,
            "Update on your NGO registration request - Give-AID",
            EmailTemplates.NgoRejected(application.ContactPerson, application.OrganizationName, reason));

        TempData["Success"] = sent
            ? $"The request from \"{application.OrganizationName}\" was rejected and the NGO was notified by email."
            : $"The request from \"{application.OrganizationName}\" was rejected, but the email could not be sent. Please contact them yourself.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Delete ----------

    // Removes a request (for example spam). An NGO that was already approved stays listed.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var application = await _db.NgoApplications.FindAsync(id);
        if (application == null)
            return NotFound();

        _db.NgoApplications.Remove(application);
        await _db.SaveChangesAsync();

        TempData["Success"] = "The request was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // Adds the request's city to the master city list so it appears in dropdowns.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCity(int id)
    {
        var application = await _db.NgoApplications.FindAsync(id);
        if (application == null)
            return NotFound();

        var name = application.City?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            TempData["Error"] = "This request has no city to add.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var exists = await _db.Cities.AnyAsync(c => c.Name.ToLower() == name.ToLower());
        if (exists)
        {
            TempData["Success"] = $"\"{name}\" is already in the city list.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.Cities.Add(new City { Name = name });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"City \"{name}\" was added to the dropdown list.";
        return RedirectToAction(nameof(Details), new { id });
    }
}