using System.Security.Claims;
using GiveAid.Web.Data;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var firstOfMonth = new DateTime(today.Year, today.Month, 1);
        var sixMonthsStart = firstOfMonth.AddMonths(-5);

        var recentMonthDonations = await _db.Donations
            .AsNoTracking()
            .Where(d => d.DonatedOn >= sixMonthsStart)
            .Select(d => new { d.DonatedOn, d.Amount })
            .ToListAsync();

        var monthlyTotals = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var monthDate = sixMonthsStart.AddMonths(offset);
                var matches = recentMonthDonations
                    .Where(d => d.DonatedOn.Year == monthDate.Year && d.DonatedOn.Month == monthDate.Month)
                    .ToList();

                return new MonthlyDonationTotal
                {
                    Label = monthDate.ToString("MMM yyyy"),
                    Total = matches.Sum(m => m.Amount),
                    Count = matches.Count
                };
            })
            .ToList();

        var model = new AdminDashboardViewModel
        {
            AdminName = User.FindFirstValue(ClaimTypes.Name) ?? "Administrator",
            AdminEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,

            TotalMembers = await _db.Members.CountAsync(m => m.Role == "User"),
            ActiveMembers = await _db.Members.CountAsync(m => m.Role == "User" && m.IsActive),
            TotalDonations = await _db.Donations.CountAsync(),
            TotalRaised = await _db.Donations.SumAsync(d => (decimal?)d.Amount) ?? 0,
            RaisedThisMonth = await _db.Donations
                .Where(d => d.DonatedOn >= firstOfMonth)
                .SumAsync(d => (decimal?)d.Amount) ?? 0,

            // Items waiting for the admin
            UnansweredQueries = await _db.UserQueries.CountAsync(q => q.Reply == null),
            UnreadMessages = await _db.ContactMessages.CountAsync(m => !m.IsRead),
            PendingNgoRequests = await _db.NgoApplications.CountAsync(a => a.Status == "Pending"),
            UpcomingPrograms = await _db.Programs.CountAsync(p => p.EventDate >= today),
            TotalPrograms = await _db.Programs.CountAsync(),
            ActiveCauses = await _db.Causes.CountAsync(c => c.IsActive),
            TotalCauses = await _db.Causes.CountAsync(),
            NgoCount = await _db.Ngos.CountAsync(),

            RecentDonations = await _db.Donations
                .AsNoTracking()
                .Include(d => d.Member)
                .Include(d => d.Cause)
                .OrderByDescending(d => d.DonatedOn)
                .Take(6)
                .ToListAsync(),

            RecentMembers = await _db.Members
                .AsNoTracking()
                .Where(m => m.Role == "User")
                .OrderByDescending(m => m.RegisteredOn)
                .Take(5)
                .ToListAsync(),

            RecentNgos = await _db.Ngos
                .AsNoTracking()
                .OrderByDescending(n => n.AddedOn)
                .Take(4)
                .ToListAsync(),

            RecentNgoRequests = await _db.NgoApplications
                .AsNoTracking()
                .Where(a => a.Status == "Pending")
                .OrderByDescending(a => a.SubmittedOn)
                .Take(3)
                .ToListAsync(),

            UpcomingProgramsList = await _db.Programs
                .AsNoTracking()
                .Where(p => p.EventDate >= today)
                .OrderBy(p => p.EventDate)
                .Take(3)
                .ToListAsync(),

            TotalsByCause = await _db.Donations
                .AsNoTracking()
                .Where(d => d.Cause != null)
                .GroupBy(d => d.Cause!.Name)
                .Select(g => new CauseTotal { Cause = g.Key, Total = g.Sum(d => d.Amount) })
                .OrderByDescending(c => c.Total)
                .ToListAsync(),

            MonthlyTotals = monthlyTotals
        };

        return View(model);
    }
}
