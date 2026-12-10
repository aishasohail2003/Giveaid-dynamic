using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A registered person on the website (public user or admin)
public class Member
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    // Passwords are never stored in plain text, only the hash
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    // Personal and professional data requested by the specification
    [StringLength(100)]
    public string? Occupation { get; set; }

    [StringLength(150)]
    public string? Organization { get; set; }

    // "Admin" or "User"
    [Required, StringLength(10)]
    public string Role { get; set; } = "User";

    public DateTime RegisteredOn { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true;

    // Personal quick-donate QR token (/d/{DonorCode}) and masked summary of last used card
    [StringLength(32)]
    public string? DonorCode { get; set; }

    [StringLength(100)]
    public string? SavedCardHolderName { get; set; }

    [StringLength(20)]
    public string? SavedCardType { get; set; }

    [StringLength(4)]
    public string? SavedCardLast4 { get; set; }

    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
}