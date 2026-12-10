using System.ComponentModel.DataAnnotations;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace GiveAid.Web.ViewModels;

// Express donation page opened when a member scans their personal QR code (/d/{code})
public class QuickDonateViewModel
{
    [Required]
    public string DonorCode { get; set; } = string.Empty;

    [ValidateNever] public string DonorName { get; set; } = string.Empty;
    [ValidateNever] public bool HasSavedCard { get; set; }
    [ValidateNever] public string? SavedCardHolderName { get; set; }
    [ValidateNever] public string? SavedCardType { get; set; }
    [ValidateNever] public string? SavedCardLast4 { get; set; }

    [ValidateNever] public List<Cause> Causes { get; set; } = new();
    [ValidateNever] public List<AmountRange> AmountRanges { get; set; } = new();

    [Required(ErrorMessage = "Please select a cause")]
    [Display(Name = "Cause")]
    public int? CauseId { get; set; }

    [Required(ErrorMessage = "Enter the amount you wish to donate")]
    [Range(100, 1000000, ErrorMessage = "Amount must be between Rs. 100 and Rs. 1,000,000")]
    [Display(Name = "Amount (Rs.)")]
    public decimal? Amount { get; set; }

    // Optional replacement card. When UseNewCard is true (or no card is saved yet),
    // these fields are required and the donation uses the newly entered card.
    public bool UseNewCard { get; set; }

    [Display(Name = "Card type")]
    public string CardType { get; set; } = "Credit Card";

    [Display(Name = "Name on card")]
    public string? CardHolderName { get; set; }

    [Display(Name = "Card number")]
    public string? CardNumber { get; set; }

    [Display(Name = "Expiry month")]
    public int? ExpiryMonth { get; set; }

    [Display(Name = "Expiry year")]
    public int? ExpiryYear { get; set; }

    [Display(Name = "CVV")]
    public string? Cvv { get; set; }
}
