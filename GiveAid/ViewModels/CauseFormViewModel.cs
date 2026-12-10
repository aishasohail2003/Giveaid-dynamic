using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// The Add / Edit cause form. It carries the cover image upload as well,
// which the Cause model itself cannot hold.
public class CauseFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a name"), StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    // Empty means "no goal": the website then shows no progress bar for this cause
    [Range(1, 1000000000, ErrorMessage = "Goal must be between 1 and 1,000,000,000")]
    [Display(Name = "Goal amount (Rs.)")]
    public decimal? GoalAmount { get; set; }

    [Display(Name = "Active (shown on the donation form)")]
    public bool IsActive { get; set; } = true;

    // The newly chosen cover photo (optional)
    [Display(Name = "Cover image")]
    public IFormFile? CoverImage { get; set; }

    // The photo already saved for this cause, shown as a preview when editing
    public string? ExistingImagePath { get; set; }
}