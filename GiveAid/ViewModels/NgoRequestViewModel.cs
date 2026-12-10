using System.ComponentModel.DataAnnotations;
using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

// Public "Register your NGO" form
public class RegisterNgoViewModel
{
    [Required(ErrorMessage = "Organisation name is required"), StringLength(150)]
    [Display(Name = "Organisation name")]
    public string OrganizationName { get; set; } = string.Empty;

    [StringLength(60)]
    [Display(Name = "Registration number (optional)")]
    public string? RegistrationNumber { get; set; }

    [Required(ErrorMessage = "Contact person is required"), StringLength(100)]
    [Display(Name = "Contact person")]
    public string ContactPerson { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    [StringLength(150)]
    [Display(Name = "Official email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required")]
    [RegularExpression(@"^[0-9+\-\s]{7,20}$", ErrorMessage = "Enter a valid phone number")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "City is required"), StringLength(80)]
    public string City { get; set; } = string.Empty;

    // Used when the NGO's city is not in the dropdown
    [StringLength(80)]
    [Display(Name = "Other city")]
    public string? OtherCity { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(250)]
    [Display(Name = "Website (optional)")]
    public string? Website { get; set; }

    [Required(ErrorMessage = "Please describe what your NGO does")]
    [StringLength(1000, MinimumLength = 30, ErrorMessage = "Please write between 30 and 1000 characters")]
    [Display(Name = "What does your NGO do?")]
    public string Description { get; set; } = string.Empty;

    // Honeypot: hidden from people, so only bots fill it in
    public string? Fax { get; set; }
}

// Admin list of requests with the counts for the status tabs
public class NgoRequestListViewModel
{
    public List<NgoApplication> Items { get; set; } = new();
    public string Status { get; set; } = NgoApplication.Pending;   // Pending / Approved / Rejected / All
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
}