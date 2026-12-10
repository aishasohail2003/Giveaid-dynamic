using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

// Donations list with its filters and paging
public class AdminDonationListViewModel
{
    public List<Donation> Items { get; set; } = new();
    public List<Cause> Causes { get; set; } = new();

    // Current filter values (kept in the form after searching)
    public string? Search { get; set; }
    public int? CauseId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;

    // Totals for everything matching the filters, not just the current page
    public int TotalCount { get; set; }
    public decimal TotalAmount { get; set; }
}