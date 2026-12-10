using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// A user invites a friend to join the cause by email
public class InviteViewModel
{
    [Required(ErrorMessage = "Friend's name is required"), StringLength(100)]
    [Display(Name = "Friend's name")]
    public string FriendName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Friend's email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    [Display(Name = "Friend's email")]
    public string FriendEmail { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Personal message (optional)")]
    public string? PersonalMessage { get; set; }
}