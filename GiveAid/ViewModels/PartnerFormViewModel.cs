using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// Add / edit form for a partner company
public class PartnerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Company name is required"), StringLength(120)]
    [Display(Name = "Company name")]
    public string Name { get; set; } = string.Empty;

    [Url(ErrorMessage = "Enter a full web address such as https://example.com"), StringLength(250)]
    [Display(Name = "Website (optional)")]
    public string? WebsiteUrl { get; set; }

    [Display(Name = "Show on the website")]
    public bool IsActive { get; set; } = true;

    // The logo already saved (edit only), shown as a preview
    public string? ExistingLogoPath { get; set; }

    // A new logo to upload
    [Display(Name = "Logo")]
    public IFormFile? Logo { get; set; }
}