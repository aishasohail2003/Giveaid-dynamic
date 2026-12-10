using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// Public Contact Us form
public class ContactViewModel
{
    // Topics shown in the dropdown (also used to validate the posted value)
    public static readonly string[] Topics =
    {
        "General enquiry", "Donation", "Volunteering", "Partnership", "Programs", "Technical problem"
    };

    [Required(ErrorMessage = "Please choose a topic")]
    public string Topic { get; set; } = "General enquiry";

    [Required(ErrorMessage = "Your name is required"), StringLength(100)]
    [Display(Name = "Your name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Your email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    [StringLength(150)]
    [Display(Name = "Your email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Subject is required"), StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please write your message")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Message must be between 10 and 2000 characters")]
    public string Message { get; set; } = string.Empty;

    // Honeypot: hidden from people, so only bots fill it in
    public string? Website { get; set; }
}