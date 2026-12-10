using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A donation cause such as Children, Education or Health.
// Each cause also works as a campaign: it can have a cover image and a fundraising
// goal, which the website shows as a progress bar.
public class Cause
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    // Cover photo shown on the campaign card, for example /images/causes/abc.jpg
    [StringLength(250)]
    public string? ImagePath { get; set; }

    // Fundraising target in Rs. Leave empty for a cause with no goal (no progress bar is shown)
    [Range(1, 1000000000, ErrorMessage = "Goal must be between 1 and 1,000,000,000")]
    [Display(Name = "Goal amount (Rs.)")]
    public decimal? GoalAmount { get; set; }

    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
}