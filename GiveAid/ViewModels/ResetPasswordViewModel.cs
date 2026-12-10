using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// Step 2 of "Forgot password": confirm the emailed code and choose a new password
public class ResetPasswordViewModel
{
    [Required(ErrorMessage = "Enter the 6-digit code")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The code is 6 digits")]
    [Display(Name = "Reset code")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required")]
    [StringLength(60, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    [RegularExpression(@"^(?=.*\d)(?=.*[^A-Za-z0-9\s])[A-Z].{7,59}$",
        ErrorMessage = "Password must start with an uppercase letter and include at least one number and one special character")]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm the new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string MaskedEmail { get; set; } = string.Empty;
}
