using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Services;

public class DonationAnalyzerService
{
    private readonly AppDbContext _db;

    public DonationAnalyzerService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserDonationAnalysis> AnalyzeUserAsync(int memberId)
    {
        var donations = await _db.Donations
            .AsNoTracking()
            .Include(d => d.Cause)
            .Where(d => d.MemberId == memberId)
            .OrderByDescending(d => d.DonatedOn)
            .ToListAsync();

        var successful = donations.Where(d => d.Status == "Success").ToList();
        var total = successful.Sum(d => d.Amount);
        var count = successful.Count;
        var now = DateTime.Today;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var last6Start = monthStart.AddMonths(-5);

        var monthly = Enumerable.Range(0, 6)
            .Select(i =>
            {
                var m = last6Start.AddMonths(i);
                var items = successful.Where(d => d.DonatedOn.Year == m.Year && d.DonatedOn.Month == m.Month).ToList();
                return new DonationTrendPoint { Label = m.ToString("MMM yyyy"), Amount = items.Sum(x => x.Amount), Count = items.Count };
            }).ToList();

        var byCause = successful
            .Where(d => d.Cause != null)
            .GroupBy(d => d.Cause!.Name)
            .Select(g => new DonationCausePoint { Cause = g.Key, Amount = g.Sum(x => x.Amount), Count = g.Count() })
            .OrderByDescending(x => x.Amount)
            .ToList();

        var insights = new List<string>();
        if (count == 0)
        {
            insights.Add("No successful donations found yet. Make your first donation to unlock personalized insights.");
        }
        else
        {
            var avg = total / count;
            var max = successful.Max(d => d.Amount);
            var topCause = byCause.FirstOrDefault()?.Cause ?? "N/A";
            var thisMonth = successful.Where(d => d.DonatedOn >= monthStart).Sum(d => d.Amount);
            var prevMonthStart = monthStart.AddMonths(-1);
            var prevMonth = successful.Where(d => d.DonatedOn >= prevMonthStart && d.DonatedOn < monthStart).Sum(d => d.Amount);
            var activeMonths = monthly.Count(m => m.Count > 0);

            insights.Add($"You have donated Rs. {total:N0} across {count} successful donation(s), averaging Rs. {avg:N0} per donation.");
            insights.Add($"Your top supported cause is \"{topCause}\".");
            insights.Add($"Largest single donation: Rs. {max:N0}.");
            insights.Add($"You donated in {activeMonths} of the last 6 months.");

            if (prevMonth > 0)
            {
                var change = ((thisMonth - prevMonth) / prevMonth) * 100m;
                var direction = change >= 0 ? "up" : "down";
                insights.Add($"This month's giving is {direction} {Math.Abs(change):N0}% compared to last month (Rs. {thisMonth:N0} vs Rs. {prevMonth:N0}).");
            }
            else if (thisMonth > 0)
            {
                insights.Add($"You have donated Rs. {thisMonth:N0} this month. Keep the momentum going!");
            }

            var lastDonation = successful.FirstOrDefault()?.DonatedOn;
            if (lastDonation.HasValue)
            {
                var days = (DateTime.Now - lastDonation.Value).TotalDays;
                if (days > 45) insights.Add($"It's been {(int)days} days since your last donation. Consider supporting a cause again.");
                else insights.Add($"Your last donation was {(int)days} day(s) ago. Great consistency!");
            }

            if (byCause.Count == 1) insights.Add("You support one cause. Exploring other causes can diversify your impact.");
            else if (byCause.Count >= 3) insights.Add($"You support {byCause.Count} causes - strong impact diversity.");
        }

        return new UserDonationAnalysis
        {
            TotalDonated = total,
            DonationCount = count,
            AverageDonation = count > 0 ? total / count : 0,
            LargestDonation = count > 0 ? successful.Max(d => d.Amount) : 0,
            ThisMonthDonated = successful.Where(d => d.DonatedOn >= monthStart).Sum(d => d.Amount),
            CausesSupported = byCause.Count,
            MonthlyTrend = monthly,
            CauseBreakdown = byCause,
            RecentDonations = donations.Take(10).ToList(),
            Insights = insights
        };
    }

    public async Task<AdminDonationAnalysis> AnalyzeAllAsync()
    {
        var donations = await _db.Donations
            .AsNoTracking()
            .Include(d => d.Member)
            .Include(d => d.Cause)
            .OrderByDescending(d => d.DonatedOn)
            .ToListAsync();

        var successful = donations.Where(d => d.Status == "Success").ToList();
        var now = DateTime.Today;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var last6Start = monthStart.AddMonths(-5);

        var monthly = Enumerable.Range(0, 6)
            .Select(i =>
            {
                var m = last6Start.AddMonths(i);
                var items = successful.Where(d => d.DonatedOn.Year == m.Year && d.DonatedOn.Month == m.Month).ToList();
                return new DonationTrendPoint { Label = m.ToString("MMM yyyy"), Amount = items.Sum(x => x.Amount), Count = items.Count };
            }).ToList();

        var byCause = successful
            .Where(d => d.Cause != null)
            .GroupBy(d => d.Cause!.Name)
            .Select(g => new DonationCausePoint { Cause = g.Key, Amount = g.Sum(x => x.Amount), Count = g.Count() })
            .OrderByDescending(x => x.Amount)
            .ToList();

        var byUser = successful
            .Where(d => d.Member != null)
            .GroupBy(d => new { d.MemberId, d.Member!.FullName, d.Member.Email, d.Member.City, d.Member.IsActive })
            .Select(g =>
            {
                var last = g.Max(x => x.DonatedOn);
                return new UserDonationSummary
                {
                    MemberId = g.Key.MemberId,
                    Name = g.Key.FullName,
                    Email = g.Key.Email,
                    City = g.Key.City,
                    IsActive = g.Key.IsActive,
                    TotalAmount = g.Sum(x => x.Amount),
                    DonationCount = g.Count(),
                    AverageAmount = g.Average(x => x.Amount),
                    LastDonationOn = last,
                    TopCause = g.Where(x => x.Cause != null)
                        .GroupBy(x => x.Cause!.Name)
                        .OrderByDescending(x => x.Sum(y => y.Amount))
                        .Select(x => x.Key)
                        .FirstOrDefault() ?? "N/A"
                };
            })
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        var total = successful.Sum(d => d.Amount);
        var insights = new List<string>();
        if (successful.Count == 0)
        {
            insights.Add("No successful donations available for analysis yet.");
        }
        else
        {
            insights.Add($"Platform total: Rs. {total:N0} from {successful.Count} successful donation(s) across {byUser.Count} donor(s).");
            if (byCause.Any()) insights.Add($"Top cause by amount: \"{byCause.First().Cause}\" (Rs. {byCause.First().Amount:N0}).");
            if (byUser.Any()) insights.Add($"Top donor: {byUser.First().Name} (Rs. {byUser.First().TotalAmount:N0}, {byUser.First().DonationCount} donation(s)).");
            var avg = successful.Average(d => d.Amount);
            insights.Add($"Average donation amount: Rs. {avg:N0}.");
            var repeatDonors = byUser.Count(u => u.DonationCount > 1);
            insights.Add($"Repeat donors: {repeatDonors} of {byUser.Count} ({(byUser.Count == 0 ? 0 : repeatDonors * 100 / byUser.Count)}%).");
        }

        return new AdminDonationAnalysis
        {
            TotalDonated = total,
            DonationCount = successful.Count,
            DonorCount = byUser.Count,
            AverageDonation = successful.Count > 0 ? successful.Average(d => d.Amount) : 0,
            MonthlyTrend = monthly,
            CauseBreakdown = byCause,
            UserSummaries = byUser,
            AllDonations = donations,
            Insights = insights
        };
    }
}

public class DonationTrendPoint
{
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int Count { get; set; }
}

public class DonationCausePoint
{
    public string Cause { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int Count { get; set; }
}

public class UserDonationAnalysis
{
    public decimal TotalDonated { get; set; }
    public int DonationCount { get; set; }
    public decimal AverageDonation { get; set; }
    public decimal LargestDonation { get; set; }
    public decimal ThisMonthDonated { get; set; }
    public int CausesSupported { get; set; }
    public List<DonationTrendPoint> MonthlyTrend { get; set; } = new();
    public List<DonationCausePoint> CauseBreakdown { get; set; } = new();
    public List<Donation> RecentDonations { get; set; } = new();
    public List<string> Insights { get; set; } = new();
}

public class UserDonationSummary
{
    public int MemberId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? City { get; set; }
    public bool IsActive { get; set; }
    public decimal TotalAmount { get; set; }
    public int DonationCount { get; set; }
    public decimal AverageAmount { get; set; }
    public DateTime LastDonationOn { get; set; }
    public string TopCause { get; set; } = string.Empty;
}

public class AdminDonationAnalysis
{
    public decimal TotalDonated { get; set; }
    public int DonationCount { get; set; }
    public int DonorCount { get; set; }
    public decimal AverageDonation { get; set; }
    public List<DonationTrendPoint> MonthlyTrend { get; set; } = new();
    public List<DonationCausePoint> CauseBreakdown { get; set; } = new();
    public List<UserDonationSummary> UserSummaries { get; set; } = new();
    public List<Donation> AllDonations { get; set; } = new();
    public List<string> Insights { get; set; } = new();
}
