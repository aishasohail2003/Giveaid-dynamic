using System.Security.Claims;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
public class HelpCentreController : Controller
{
    private readonly AppDbContext _db;

    public HelpCentreController(AppDbContext db)
    {
        _db = db;
    }

    // Anyone can read the FAQ. Logged-in members also see the query form and their past queries.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new RaiseQueryViewModel();
        await LoadMyQueriesAsync(model);
        return View(model);
    }

    // Raising a query needs a login, because the admin's reply is tied to the member
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(AuthenticationSchemes = "UserScheme")]
    public async Task<IActionResult> Index(RaiseQueryViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadMyQueriesAsync(model);
            return View(model);
        }

        if (!TryGetMemberId(out var memberId))
            return Challenge("UserScheme");

        _db.UserQueries.Add(new UserQuery
        {
            MemberId = memberId,
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your query has been submitted. We will reply soon.";
        return RedirectToAction(nameof(Index), new { area = "User" });
    }

    private bool TryGetMemberId(out int memberId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out memberId);

    private async Task LoadMyQueriesAsync(RaiseQueryViewModel model)
    {
        if (User.Identity?.IsAuthenticated != true)
            return;

        if (!TryGetMemberId(out var memberId))
            return;

        model.MyQueries = await _db.UserQueries
            .Where(q => q.MemberId == memberId)
            .OrderByDescending(q => q.CreatedOn)
            .ToListAsync();
    }
}