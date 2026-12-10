using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A request from an NGO to join Give-AID. It stays in this table, invisible on the website
// and on every dashboard, until an admin approves it. Only then is a real Ngo record created.
public class NgoApplication
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public int Id { get; set; }

    [Required, StringLength(150)]
    public string OrganizationName { get; set; } = string.Empty;

    [StringLength(60)]
    public string? RegistrationNumber { get; set; }

    [Required, StringLength(100)]
    public string ContactPerson { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string City { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(250)]
    public string? Website { get; set; }

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    // Pending, Approved or Rejected
    [Required, StringLength(20)]
    public string Status { get; set; } = Pending;

    public DateTime SubmittedOn { get; set; } = DateTime.Now;
    public DateTime? ReviewedOn { get; set; }

    [StringLength(100)]
    public string? ReviewedBy { get; set; }

    // Shown to the NGO in the rejection email
    [StringLength(500)]
    public string? RejectionReason { get; set; }

    // Id of the Ngo record that was created when the request was approved
    public int? ApprovedNgoId { get; set; }
}