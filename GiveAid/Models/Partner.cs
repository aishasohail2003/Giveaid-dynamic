using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A company that supports Give-AID, shown with its logo on "Our Partners"
public class Partner
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    // Path of the logo inside wwwroot, for example /images/partners/abc.png
    [StringLength(250)]
    public string? LogoPath { get; set; }

    [StringLength(250)]
    public string? WebsiteUrl { get; set; }

    public bool IsActive { get; set; } = true;
}