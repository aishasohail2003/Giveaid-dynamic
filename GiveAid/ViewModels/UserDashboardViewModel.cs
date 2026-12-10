using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

// Everything shown on a registered member's dashboard
public class UserDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? Occupation { get; set; }
    public string? Organization { get; set; }
    public DateTime MemberSince { get; set; }

    public string DonorCode { get; set; } = string.Empty;
    public string QrDonateUrl { get; set; } = string.Empty;
    public string QrCodeSvg { get; set; } = string.Empty;
    public bool HasSavedCard { get; set; }
    public string? SavedCardType { get; set; }
    public string? SavedCardLast4 { get; set; }

    public decimal TotalDonated { get; set; }
    public decimal DonatedThisMonth { get; set; }
    public decimal AverageDonation { get; set; }
    public DateTime? LastDonationDate { get; set; }
    public int DonationCount { get; set; }

    // A member earns the "Verified Donor" tag after their first successful donation.
    public bool IsVerifiedDonor { get; set; }
    public int CausesSupported { get; set; }
    public string FavouriteCause { get; set; } = "Not yet";
    public int ProgramInterests { get; set; }
    public int OpenQueries { get; set; }
    public int NgoCount { get; set; }

    public List<Donation> RecentDonations { get; set; } = new();
    public List<WelfareProgram> UpcomingPrograms { get; set; } = new();
    public List<int> InterestedProgramIds { get; set; } = new();
    public List<Cause> Causes { get; set; } = new();
    public List<Ngo> AssociatedNgos { get; set; } = new();
    public List<DonorCauseBreakdown> CauseBreakdown { get; set; } = new();
    public List<ActiveCauseSummary> ActiveCausesSummary { get; set; } = new();
    public List<DonorActivityItem> RecentActivities { get; set; } = new();
    public UserQuery? LatestQuery { get; set; }
}

public class DonorCauseBreakdown
{
    public int CauseId { get; set; }
    public string CauseName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int Count { get; set; }
    public int SharePercent { get; set; }
}

public class ActiveCauseSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal CommunityTotal { get; set; }
    public int CommunityDonations { get; set; }
    public decimal UserTotal { get; set; }
}

public class DonorActivityItem
{
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Badge { get; set; } = string.Empty;
    public DateTime OccurredOn { get; set; }
}
