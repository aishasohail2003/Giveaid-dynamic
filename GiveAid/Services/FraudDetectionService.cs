using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Services;

public class FraudDetectionService
{
    private readonly AppDbContext _db;

    public FraudDetectionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<FraudAnalysisResult> AnalyzeRecentDonationsAsync(int take = 200)
    {
        var donations = await _db.Donations
            .Include(d => d.Member)
            .Include(d => d.Cause)
            .OrderByDescending(d => d.DonatedOn)
            .Take(take)
            .ToListAsync();

        if (donations.Count == 0) return new FraudAnalysisResult { ScannedCount = 0 };

        var memberIds = donations.Select(d => d.MemberId).Distinct().ToList();
        var allMemberDonations = await _db.Donations
            .Where(d => memberIds.Contains(d.MemberId))
            .OrderByDescending(d => d.DonatedOn)
            .Select(d => new { d.Id, d.MemberId, d.Amount, d.DonatedOn, d.CardLast4, d.CauseId })
            .ToListAsync();

        var byMember = allMemberDonations.GroupBy(d => d.MemberId).ToDictionary(g => g.Key, g => g.ToList());
        var amounts = allMemberDonations.Select(d => d.Amount).OrderBy(a => a).ToList();
        var highAmountThreshold = amounts.Count > 0 ? Percentile(amounts, 0.95m) : 50000m;
        if (highAmountThreshold < 25000m) highAmountThreshold = 25000m;

        var alerts = new List<FraudAlert>();

        foreach (var d in donations)
        {
            var reasons = new List<string>();
            var score = 0;
            var memberHistory = byMember.GetValueOrDefault(d.MemberId) ?? new();

            if (d.Amount >= highAmountThreshold)
            {
                score += 35;
                reasons.Add($"High amount (Rs. {d.Amount:N0}) is above the 95th percentile threshold (Rs. {highAmountThreshold:N0}).");
            }

            if (d.Amount >= 100000m)
            {
                score += 20;
                reasons.Add("Very large donation (Rs. 100,000+).");
            }

            var within10Min = memberHistory.Count(x => x.Id != d.Id && Math.Abs((x.DonatedOn - d.DonatedOn).TotalMinutes) <= 10);
            if (within10Min >= 1)
            {
                score += 25;
                reasons.Add($"Multiple donations by same member within 10 minutes ({within10Min + 1} in window).");
            }

            var sameDay = memberHistory.Count(x => x.DonatedOn.Date == d.DonatedOn.Date);
            if (sameDay >= 3)
            {
                score += 20;
                reasons.Add($"High frequency: {sameDay} donations by same member on {d.DonatedOn:dd MMM yyyy}.");
            }

            var sameAmountRecent = memberHistory.Count(x => x.Id != d.Id && x.Amount == d.Amount && Math.Abs((x.DonatedOn - d.DonatedOn).TotalHours) <= 24);
            if (sameAmountRecent >= 2)
            {
                score += 15;
                reasons.Add("Repeated identical donation amounts within 24 hours.");
            }

            var hour = d.DonatedOn.Hour;
            if (hour < 5)
            {
                score += 10;
                reasons.Add($"Unusual donation time ({d.DonatedOn:hh:mm tt}).");
            }

            if (d.Amount >= 5000m && d.Amount % 1000m == 0 && d.Amount >= highAmountThreshold * 0.8m)
            {
                score += 5;
                reasons.Add("Large round-number amount near high-value threshold.");
            }

            if (score <= 0) continue;

            var level = score >= 60 ? "High" : score >= 30 ? "Medium" : "Low";
            alerts.Add(new FraudAlert
            {
                Donation = d,
                Score = Math.Min(score, 100),
                RiskLevel = level,
                Reasons = reasons
            });
        }

        return new FraudAnalysisResult
        {
            Alerts = alerts
                .OrderByDescending(a => a.Score)
                .ThenByDescending(a => a.Donation.DonatedOn)
                .ToList(),
            ScannedCount = donations.Count
        };
    }

    private static decimal Percentile(List<decimal> sorted, decimal p)
    {
        if (sorted.Count == 1) return sorted[0];
        var pos = (sorted.Count - 1) * p;
        var lower = (int)Math.Floor(pos);
        var upper = (int)Math.Ceiling(pos);
        if (lower == upper) return sorted[lower];
        var weight = pos - lower;
        return sorted[lower] + (sorted[upper] - sorted[lower]) * weight;
    }
}

public class FraudAlert
{
    public required Donation Donation { get; set; }
    public int Score { get; set; }
    public string RiskLevel { get; set; } = "Low";
    public List<string> Reasons { get; set; } = new();
}

public class FraudAnalysisResult
{
    public List<FraudAlert> Alerts { get; set; } = new();
    public int ScannedCount { get; set; }
}
