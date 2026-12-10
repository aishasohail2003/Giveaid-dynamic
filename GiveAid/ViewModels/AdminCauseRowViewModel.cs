namespace GiveAid.Web.ViewModels;

// One line of the Causes list, with its donation totals and campaign goal
public class AdminCauseRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }
    public decimal? GoalAmount { get; set; }
    public bool IsActive { get; set; }
    public int DonationCount { get; set; }
    public decimal Total { get; set; }

    public int ProgressPercent => GoalAmount is > 0
        ? (int)Math.Min(100, Math.Round(Total / GoalAmount.Value * 100))
        : 0;
}
