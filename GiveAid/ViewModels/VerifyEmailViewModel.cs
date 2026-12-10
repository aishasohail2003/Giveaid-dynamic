using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

public class VerifyEmailViewModel
{
    [Required(ErrorMessage = "Enter the 6-digit code")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The code is 6 digits")]
    [Display(Name = "Verification code")]
    public string Code { get; set; } = string.Empty;

    public string MaskedEmail { get; set; } = string.Empty;

    // Seconds before "Resend code" is allowed again
    public int ResendWaitSeconds { get; set; }
}