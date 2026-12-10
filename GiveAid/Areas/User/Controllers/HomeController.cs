using System.Diagnostics;
using GiveAid.Web.Data;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    // Home page: donation widget, campaigns, live ticker, upcoming programs, impact numbers, partners, gallery
    public async Task<IActionResult> Index()
    {
        // A signed-in member goes straight to their dashboard instead of the
        // public landing page. Admin sign-ins use a different cookie, so they
        // still see the normal public home page.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard", new { area = "User" });

        var today = DateTime.Today;

        // Every active cause with its successful-donation total and donor count, in one query
        var campaigns = await _db.Causes
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Select(c => new CampaignCard
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                ImagePath = c.ImagePath,
                GoalAmount = c.GoalAmount,
                Raised = c.Donations
                    .Where(d => d.Status == "Success")
                    .Sum(d => (decimal?)d.Amount) ?? 0,
                DonorCount = c.Donations
                    .Where(d => d.Status == "Success")
                    .Select(d => d.MemberId)
                    .Distinct()
                    .Count()
            })
            .ToListAsync();

        // Use the bundled cause artwork when an admin has not uploaded a cover image.
        foreach (var campaign in campaigns)
            campaign.ImagePath ??= CauseImageLookup.For(campaign.Name);

        var recentDonationsRaw = await _db.Donations
            .AsNoTracking()
            .Where(d => d.Status == "Success")
            .OrderByDescending(d => d.DonatedOn)
            .Take(8)
            .Select(d => new
            {
                DonorName = d.Member != null ? d.Member.FullName : "Supporter",
                CauseName = d.Cause != null ? d.Cause.Name : "Welfare",
                d.Amount,
                d.DonatedOn
            })
            .ToListAsync();

        var now = DateTime.Now;
        var ticker = recentDonationsRaw
            .Select(d => new DonationTickerItem
            {
                DonorDisplay = FormatDonorDisplay(d.DonorName),
                CauseName = d.CauseName,
                Amount = d.Amount,
                TimeAgo = FormatTimeAgo(now - d.DonatedOn)
            })
            .ToList();

        var model = new HomeViewModel
        {
            // The next three upcoming programs
            UpcomingPrograms = await _db.Programs
                .AsNoTracking()
                .Where(p => p.EventDate >= today)
                .OrderBy(p => p.EventDate)
                .Take(3)
                .ToListAsync(),

            Partners = await _db.Partners
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync(),

            // Dropdown data for the "choose your donation" box
            Causes = await _db.Causes
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync(),

            AmountRanges = await _db.AmountRanges
                .AsNoTracking()
                .OrderBy(a => a.SortOrder)
                .ToListAsync(),

            // Six most recent gallery photos
            Gallery = await _db.GalleryImages
                .AsNoTracking()
                .OrderByDescending(g => g.UploadedOn)
                .Take(6)
                .ToListAsync(),

            // Campaigns with a goal come first, then alphabetically. Six are shown.
            Campaigns = campaigns
                .OrderByDescending(c => c.HasGoal)
                .ThenBy(c => c.Name)
                .Take(6)
                .ToList(),

            RecentTickerDonations = ticker,

            // Impact counters
            PeopleImpacted = await _db.Donations.Select(d => d.MemberId).Distinct().CountAsync(),
            TotalRaised = await _db.Donations.Where(d => d.Status == "Success").SumAsync(d => (decimal?)d.Amount) ?? 0,
            NgoCount = await _db.Ngos.CountAsync(),
            ProgramCount = await _db.Programs.CountAsync()
        };

        return View(model);
    }

    // Friendly error page (set in WelfareProgram.cs for production)
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewBag.RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }

    private static string FormatDonorDisplay(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "A supporter";
        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{parts[0]} {char.ToUpperInvariant(parts[^1][0])}."
            : parts[0];
    }

    private static string FormatTimeAgo(TimeSpan age)
    {
        if (age.TotalMinutes < 1) return "just now";
        if (age.TotalHours < 1) return $"{(int)age.TotalMinutes}m ago";
        if (age.TotalDays < 1) return $"{(int)age.TotalHours}h ago";
        if (age.TotalDays < 30) return $"{(int)age.TotalDays}d ago";
        return $"{Math.Max(1, (int)(age.TotalDays / 30))}mo ago";
    }
}
