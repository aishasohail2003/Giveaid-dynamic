using System.Security.Claims;
using GiveAid.Web.Data;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
[Authorize(AuthenticationSchemes = "UserScheme")]
public class DashboardController(AppDbContext db, IQrCodeService qr, DonationAnalyzerService analyzer) : Controller
{
    public async Task<IActionResult> Index()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member is null)
            return Challenge("UserScheme");

        if (string.IsNullOrWhiteSpace(member.DonorCode))
        {
            member.DonorCode = DonorCodeGenerator.NewCode();
            await db.SaveChangesAsync();
        }

        var donations = await db.Donations
            .AsNoTracking()
            .Include(d => d.Cause)
            .Where(d => d.MemberId == memberId)
            .OrderByDescending(d => d.DonatedOn)
            .ToListAsync();

        var successfulDonations = donations.Where(d => d.Status == "Success").ToList();
        var totalDonated = successfulDonations.Sum(d => d.Amount);
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        var causeBreakdown = successfulDonations
            .Where(d => d.Cause != null)
            .GroupBy(d => new { d.CauseId, d.Cause!.Name })
            .Select(g =>
            {
                var amount = g.Sum(d => d.Amount);
                var share = totalDonated > 0 ? (int)Math.Round(amount / totalDonated * 100) : 0;
                return new DonorCauseBreakdown
                {
                    CauseId = g.Key.CauseId,
                    CauseName = g.Key.Name,
                    Amount = amount,
                    Count = g.Count(),
                    SharePercent = share
                };
            })
            .OrderByDescending(c => c.Amount)
            .ToList();

        var activeCauses = await db.Causes
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var causeTotalsLookup = await db.Donations
            .AsNoTracking()
            .Where(d => d.Status == "Success")
            .GroupBy(d => d.CauseId)
            .Select(g => new { CauseId = g.Key, Total = g.Sum(d => d.Amount), Count = g.Count() })
            .ToDictionaryAsync(x => x.CauseId, x => x);

        var userCauseTotals = successfulDonations
            .GroupBy(d => d.CauseId)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Amount));

        var activeCausesSummary = activeCauses
            .Select(c =>
            {
                causeTotalsLookup.TryGetValue(c.Id, out var comm);
                userCauseTotals.TryGetValue(c.Id, out var userSum);
                return new ActiveCauseSummary
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    CommunityTotal = comm?.Total ?? 0,
                    CommunityDonations = comm?.Count ?? 0,
                    UserTotal = userSum
                };
            })
            .ToList();

        var interests = await db.ProgramInterests
            .AsNoTracking()
            .Include(i => i.Program)
            .Where(i => i.MemberId == memberId)
            .OrderByDescending(i => i.SubmittedOn)
            .ToListAsync();

        var queries = await db.UserQueries
            .AsNoTracking()
            .Where(q => q.MemberId == memberId)
            .OrderByDescending(q => q.CreatedOn)
            .ToListAsync();

        // Build chronological real activity feed from member's own database records
        var activities = new List<DonorActivityItem>();
        foreach (var d in donations.Take(4))
        {
            activities.Add(new DonorActivityItem
            {
                Title = $"Donated Rs. {d.Amount:N0} to {d.Cause?.Name ?? "Cause"}",
                Detail = $"Ref: {d.TransactionRef} · {d.CardType} •••• {d.CardLast4}",
                Badge = "Donation",
                OccurredOn = d.DonatedOn
            });
        }
        foreach (var i in interests.Take(3))
        {
            activities.Add(new DonorActivityItem
            {
                Title = $"Expressed interest in {i.Program?.Title ?? "a program"}",
                Detail = string.IsNullOrWhiteSpace(i.Message) ? "Volunteer / participation request submitted" : i.Message,
                Badge = "Program",
                OccurredOn = i.SubmittedOn
            });
        }
        foreach (var q in queries.Take(3))
        {
            activities.Add(new DonorActivityItem
            {
                Title = string.IsNullOrWhiteSpace(q.Reply) ? $"Raised query: {q.Subject}" : $"Support replied: {q.Subject}",
                Detail = string.IsNullOrWhiteSpace(q.Reply) ? "Awaiting team response" : q.Reply,
                Badge = "Support",
                OccurredOn = q.RepliedOn ?? q.CreatedOn
            });
        }
        activities.Add(new DonorActivityItem
        {
            Title = "Joined Give-AID",
            Detail = "Member account verified and activated",
            Badge = "Account",
            OccurredOn = member.RegisteredOn
        });

        var latestCard = successfulDonations.FirstOrDefault();
        var cardType = !string.IsNullOrWhiteSpace(member.SavedCardType) ? member.SavedCardType : latestCard?.CardType;
        var cardLast4 = !string.IsNullOrWhiteSpace(member.SavedCardLast4) ? member.SavedCardLast4 : latestCard?.CardLast4;
        var qrUrl = Url.RouteUrl("quickdonate", new { code = member.DonorCode }, Request.Scheme) ?? $"/d/{member.DonorCode}";

        var model = new UserDashboardViewModel
        {
            FullName = member.FullName,
            Email = member.Email,
            Phone = member.Phone,
            City = member.City,
            Occupation = member.Occupation,
            Organization = member.Organization,
            MemberSince = member.RegisteredOn,
            DonorCode = member.DonorCode!,
            QrDonateUrl = qrUrl,
            QrCodeSvg = qr.GenerateSvg(qrUrl, 5),
            HasSavedCard = !string.IsNullOrWhiteSpace(cardLast4),
            SavedCardType = cardType,
            SavedCardLast4 = cardLast4,

            TotalDonated = totalDonated,
            DonatedThisMonth = successfulDonations
                .Where(d => d.DonatedOn >= monthStart)
                .Sum(d => d.Amount),
            AverageDonation = successfulDonations.Count > 0 ? totalDonated / successfulDonations.Count : 0,
            LastDonationDate = donations.FirstOrDefault()?.DonatedOn,
            DonationCount = donations.Count,
            IsVerifiedDonor = successfulDonations.Count > 0,
            CausesSupported = donations.Select(d => d.CauseId).Distinct().Count(),
            FavouriteCause = causeBreakdown.FirstOrDefault()?.CauseName ?? "Not yet",
            ProgramInterests = interests.Count,
            OpenQueries = queries.Count(q => q.Reply == null),
            NgoCount = await db.Ngos.CountAsync(),

            RecentDonations = donations.Take(6).ToList(),
            Causes = activeCauses.Take(6).ToList(),
            ActiveCausesSummary = activeCausesSummary,
            CauseBreakdown = causeBreakdown,
            AssociatedNgos = await db.Ngos
                .AsNoTracking()
                .OrderByDescending(n => n.AddedOn)
                .Take(4)
                .ToListAsync(),
            UpcomingPrograms = await db.Programs
                .AsNoTracking()
                .Where(p => p.EventDate >= DateTime.Today)
                .OrderBy(p => p.EventDate)
                .Take(4)
                .ToListAsync(),
            InterestedProgramIds = interests.Select(i => i.ProgramId).Distinct().ToList(),
            RecentActivities = activities.OrderByDescending(a => a.OccurredOn).Take(6).ToList(),
            LatestQuery = queries.FirstOrDefault()
        };

        return View(model);
    }

    public async Task<IActionResult> Analyzer()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId);
        if (member is null) return Challenge("UserScheme");

        ViewData["MemberName"] = member.FullName;
        var analysis = await analyzer.AnalyzeUserAsync(memberId);
        return View(analysis);
    }
}
