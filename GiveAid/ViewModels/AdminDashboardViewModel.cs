using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

// Everything the admin dashboard shows
public class AdminDashboardViewModel
{
    public string AdminName { get; set; } = "Administrator";
    public string AdminEmail { get; set; } = string.Empty;

    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int TotalDonations { get; set; }
    public decimal TotalRaised { get; set; }
    public decimal RaisedThisMonth { get; set; }
    public int UnansweredQueries { get; set; }
    public int UnreadMessages { get; set; }
    public int PendingNgoRequests { get; set; }
    public int UpcomingPrograms { get; set; }
    public int TotalPrograms { get; set; }
    public int ActiveCauses { get; set; }
    public int TotalCauses { get; set; }
    public int NgoCount { get; set; }

    public List<Donation> RecentDonations { get; set; } = new();
    public List<Member> RecentMembers { get; set; } = new();
    public List<Ngo> RecentNgos { get; set; } = new();
    public List<NgoApplication> RecentNgoRequests { get; set; } = new();
    public List<WelfareProgram> UpcomingProgramsList { get; set; } = new();
    public List<CauseTotal> TotalsByCause { get; set; } = new();
    public List<MonthlyDonationTotal> MonthlyTotals { get; set; } = new();
}

// Amount raised for one cause
public class CauseTotal
{
    public string Cause { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

// Monthly donation trend point for analytics charts
public class MonthlyDonationTotal
{
    public string Label { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public int Count { get; set; }
}
