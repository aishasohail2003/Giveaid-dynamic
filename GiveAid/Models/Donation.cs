using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// One completed donation transaction
public class Donation
{
    public int Id { get; set; }

    public int MemberId { get; set; }
    public Member? Member { get; set; }

    public int CauseId { get; set; }
    public Cause? Cause { get; set; }

    public decimal Amount { get; set; }

    // Payment details (dummy gateway). The card is saved with the donation so
    // the member can pay next time by choosing only a cause and an amount.
    [Required, StringLength(100)]
    public string CardHolderName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string CardType { get; set; } = string.Empty;   // Credit Card / Debit Card

    [StringLength(23)]
    public string? CardNumber { get; set; }                // digits only

    public int? ExpiryMonth { get; set; }

    public int? ExpiryYear { get; set; }

    [Required, StringLength(4)]
    public string CardLast4 { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string TransactionRef { get; set; } = string.Empty;

    [StringLength(20)]
    public string Status { get; set; } = "Success";

    public DateTime DonatedOn { get; set; } = DateTime.Now;
}