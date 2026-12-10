using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

// Everything the home page needs in one object
public class HomeViewModel
{
    public List<WelfareProgram> UpcomingPrograms { get; set; } = new();
    public List<Partner> Partners { get; set; } = new();
    public List<Cause> Causes { get; set; } = new();
    public List<AmountRange> AmountRanges { get; set; } = new();
    public List<GalleryImage> Gallery { get; set; } = new();

    // Active causes shown as campaign cards with progress bars
    public List<CampaignCard> Campaigns { get; set; } = new();

    // Recent donations shown in the home page live ticker
    public List<DonationTickerItem> RecentTickerDonations { get; set; } = new();

    // Impact counters shown on the home page
    public int PeopleImpacted { get; set; }
    public decimal TotalRaised { get; set; }
    public int NgoCount { get; set; }
    public int ProgramCount { get; set; }
}

// One campaign tile: a cause with its cover photo and how close it is to its goal
public class CampaignCard
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }

    // Null when the admin did not set a goal for this cause
    public decimal? GoalAmount { get; set; }

    // Total of successful donations to this cause
    public decimal Raised { get; set; }

    // Number of different members who donated to this cause
    public int DonorCount { get; set; }

    public bool HasGoal => GoalAmount is > 0;

    // 0 to 100, used for the progress bar width
    public int Percent => HasGoal
        ? (int)Math.Min(100, Math.Round(Raised / GoalAmount!.Value * 100))
        : 0;

    // True once the goal has been reached or passed
    public bool IsFunded => HasGoal && Raised >= GoalAmount!.Value;
}

public class DonationTickerItem
{
    public string DonorDisplay { get; set; } = "Supporter";
    public string CauseName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}