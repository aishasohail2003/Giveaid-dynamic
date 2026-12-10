using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

// One line of the Programs list
public class AdminProgramRow
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string? Location { get; set; }
    public string? ImagePath { get; set; }
    public int InterestCount { get; set; }
    public bool IsUpcoming => EventDate.Date >= DateTime.Today;
}

// Members who want to take part in one program
public class AdminProgramInterestsViewModel
{
    public WelfareProgram Program { get; set; } = null!;
    public List<ProgramInterest> Interests { get; set; } = new();
}

// One line of the Members list
public class AdminMemberRow
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? City { get; set; }
    public DateTime RegisteredOn { get; set; }
    public bool IsActive { get; set; }
    public int DonationCount { get; set; }
    public decimal TotalGiven { get; set; }

    // Tagged once the member has completed at least one successful donation.
    public bool IsVerifiedDonor { get; set; }
}

public class AdminMemberListViewModel
{
    public List<AdminMemberRow> Items { get; set; } = new();
    public string? Search { get; set; }
    public string Status { get; set; } = "all";      // all / active / inactive
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}

// Full profile of one member
public class AdminMemberDetailsViewModel
{
    public Member Member { get; set; } = null!;
    public List<Donation> Donations { get; set; } = new();
    public int QueryCount { get; set; }
    public int InterestCount { get; set; }
    public decimal TotalGiven => Donations.Sum(d => d.Amount);
    public bool IsVerifiedDonor => Donations.Any(d => d.Status == "Success");
}