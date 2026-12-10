using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.ViewModels;

// Registration form: personal and professional data
public class RegisterViewModel
{
    [Required(ErrorMessage = "Full name is required"), StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(60, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    [RegularExpression(@"^(?=.*\d)(?=.*[^A-Za-z0-9\s])[A-Z].{7,59}$",
        ErrorMessage = "Password must start with an uppercase letter and include at least one number and one special character")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required")]
    [RegularExpression(@"^[0-9+\-\s]{7,20}$", ErrorMessage = "Enter a valid phone number")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(80)]
    public string? City { get; set; }

    // Professional data
    [StringLength(100)]
    public string? Occupation { get; set; }

    [StringLength(150)]
    [Display(Name = "Company / Organization")]
    public string? Organization { get; set; }

    public string? ReturnUrl { get; set; }
}