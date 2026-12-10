using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

public class AboutPageEditViewModel
{
    public int Id { get; set; }

    // Fixed: the web address of the page never changes (read-only on screen)
    public string Slug { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required"), StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Page content cannot be empty"), StringLength(20000)]
    [Display(Name = "Page content (HTML)")]
    public string Content { get; set; } = string.Empty;
}