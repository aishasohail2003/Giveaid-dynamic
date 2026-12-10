using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// Editable content page under "About us"
// (What we do, Our mission, Our team, Career with us, ...)
public class AboutPage
{
    public int Id { get; set; }

    // URL-friendly name, for example "our-mission"
    [Required, StringLength(60)]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    // HTML content that the admin edits
    [Required]
    public string Content { get; set; } = string.Empty;

    public int SortOrder { get; set; }
    public DateTime UpdatedOn { get; set; } = DateTime.Now;
}