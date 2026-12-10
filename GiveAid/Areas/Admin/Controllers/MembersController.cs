using GiveAid.Web.Data;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class MembersController : AdminBaseController
{
    private const int PageSize = 15;
    private readonly AppDbContext _db;

    public MembersController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, string status = "all", int page = 1)
    {
        // Only public members are listed here; admin accounts are not shown
        var query = _db.Members.Where(m => m.Role == "User");

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(m => m.FullName.Contains(s) || m.Email.Contains(s)
                                  || (m.Phone != null && m.Phone.Contains(s))
                                  || (m.City != null && m.City.Contains(s)));
        }
        if (status == "active")
            query = query.Where(m => m.IsActive);
        else if (status == "inactive")
            query = query.Where(m => !m.IsActive);

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(m => m.RegisteredOn)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(m => new AdminMemberRow
            {
                Id = m.Id,
                FullName = m.FullName,
                Email = m.Email,
                Phone = m.Phone,
                City = m.City,
                RegisteredOn = m.RegisteredOn,
                IsActive = m.IsActive,
                DonationCount = m.Donations.Count(),
                TotalGiven = m.Donations.Sum(d => (decimal?)d.Amount) ?? 0,
                IsVerifiedDonor = m.Donations.Any(d => d.Status == "Success")
            })
            .ToListAsync();

        return View(new AdminMemberListViewModel
        {
            Items = items,
            Search = search,
            Status = status,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == id && m.Role == "User");
        if (member == null)
            return NotFound();

        var model = new AdminMemberDetailsViewModel
        {
            Member = member,
            Donations = await _db.Donations
                .Include(d => d.Cause)
                .Where(d => d.MemberId == id)
                .OrderByDescending(d => d.DonatedOn)
                .ToListAsync(),
            QueryCount = await _db.UserQueries.CountAsync(q => q.MemberId == id),
            InterestCount = await _db.ProgramInterests.CountAsync(i => i.MemberId == id)
        };

        return View(model);
    }

    // Deactivated members cannot log in; their history is kept
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, string? returnTo)
    {
        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == id && m.Role == "User");
        if (member == null)
            return NotFound();

        member.IsActive = !member.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{member.FullName} is now {(member.IsActive ? "active" : "deactivated")}.";

        return returnTo == "details"
            ? RedirectToAction(nameof(Details), new { area = "Admin", id })
            : RedirectToAction(nameof(Index), new { area = "Admin" });
    }
}