using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// Add / edit form for a program
public class ProgramFormViewModel
{
    // Categories from the specification: Education, Health Care, specially challenged children
    public static readonly string[] Categories =
    {
        "Education", "Health Care", "Specially Challenged Children", "Women Empowerment", "Community Welfare"
    };

    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required"), StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a category")]
    public string Category { get; set; } = Categories[0];

    [StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "City")]
    [StringLength(150)]
    public string? Location { get; set; }

    [Required(ErrorMessage = "Event date is required")]
    [Display(Name = "Event date")]
    public DateTime? EventDate { get; set; }

    // Image already saved (edit only), shown as a preview
    public string? ExistingImagePath { get; set; }

    [Display(Name = "WelfareProgram image")]
    public IFormFile? Image { get; set; }
}