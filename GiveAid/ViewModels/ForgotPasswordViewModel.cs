using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// Step 1 of "Forgot password": ask for the account email
public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    [StringLength(150)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;
}
