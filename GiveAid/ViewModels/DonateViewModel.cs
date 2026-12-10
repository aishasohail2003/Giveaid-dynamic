using System.ComponentModel.DataAnnotations;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace GiveAid.Web.ViewModels;

// Donation form with dummy-payment validation
public class DonateViewModel : IValidatableObject
{
    // Dropdown data, filled by the controller (not posted back)
    [ValidateNever] public List<Cause> Causes { get; set; } = new();
    [ValidateNever] public List<AmountRange> AmountRanges { get; set; } = new();

    // Card saved from the member's latest donation. When it has full details the
    // form hides the card fields and pays with the saved card instead.
    [ValidateNever] public bool HasSavedCard { get; set; }
    [ValidateNever] public string? SavedCardHolderName { get; set; }
    [ValidateNever] public string? SavedCardType { get; set; }
    [ValidateNever] public string? SavedCardLast4 { get; set; }

    [Display(Name = "Use a different card")]
    public bool UseNewCard { get; set; }

    // "By amount" dropdown, which fills the amount box as a quick pick
    [Display(Name = "Amount range")]
    public int? AmountRangeId { get; set; }

    [Required(ErrorMessage = "Enter the amount you wish to donate")]
    [Range(100, 1000000, ErrorMessage = "Amount must be between Rs. 100 and Rs. 1,000,000")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "Please select a cause")]
    [Display(Name = "Cause")]
    public int? CauseId { get; set; }

    // Payment details
    [Required(ErrorMessage = "Select the card type")]
    [Display(Name = "Card type")]
    public string CardType { get; set; } = "Credit Card";

    [Required(ErrorMessage = "Card holder name is required"), StringLength(100)]
    [RegularExpression(@"^[A-Za-z\s.'-]+$", ErrorMessage = "Name can contain letters only")]
    [Display(Name = "Name on card")]
    public string CardHolderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Card number is required")]
    [StringLength(CardRules.MaxNumberLength, MinimumLength = CardRules.MinNumberLength,
        ErrorMessage = "Card number must be between 13 and 19 digits")]
    [RegularExpression(@"^[0-9]{13,19}$", ErrorMessage = "Card number must contain 13 to 19 digits")]
    [Display(Name = "Card number")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select the expiry month")]
    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12")]
    [Display(Name = "Expiry month")]
    public int? ExpiryMonth { get; set; }

    [Required(ErrorMessage = "Select the expiry year")]
    [Display(Name = "Expiry year")]
    public int? ExpiryYear { get; set; }

    [Required(ErrorMessage = "CVV is required")]
    [RegularExpression(@"^\d{3,4}$", ErrorMessage = "CVV must be 3 or 4 digits")]
    public string Cvv { get; set; } = string.Empty;

    // Extra checks that attributes cannot express
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExpiryMonth.HasValue && ExpiryYear.HasValue)
        {
            // The dropdown only offers valid values, but a crafted POST must not
            // be able to throw an ArgumentOutOfRangeException here.
            if (ExpiryMonth.Value is < 1 or > 12 || ExpiryYear.Value is < 1 or > 9999)
            {
                yield return new ValidationResult("Enter a valid expiry date", new[] { nameof(ExpiryYear) });
            }
            else
            {
                // A card is valid until the last day of its expiry month.
                // DaysInMonth avoids the overflow of AddMonths for December 9999.
                var year = ExpiryYear.Value;
                var month = ExpiryMonth.Value;
                var lastDay = new DateTime(year, month, DateTime.DaysInMonth(year, month));
                if (lastDay < DateTime.Today)
                    yield return new ValidationResult("This card has expired", new[] { nameof(ExpiryYear) });
            }
        }
    }

}