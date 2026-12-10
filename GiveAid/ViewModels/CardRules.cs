using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace GiveAid.Web.ViewModels;

// Shared rules for the demonstration card payment fields used by both the
// standard donation form and the express QR donation form.
internal static class CardRules
{
    // Issuers use different card number lengths (13 to 19 digits). Accepting
    // only 16 digits rejected legitimate cards such as Amex (15) and newer
    // Visa/Mastercard numbers (19).
    public const int MinNumberLength = 13;
    public const int MaxNumberLength = 19;
    public static readonly string[] AllowedTypes = { "Credit Card", "Debit Card" };

    public static bool IsValidCardNumber(string? value) =>
        value is { Length: >= MinNumberLength and <= MaxNumberLength } &&
        value.All(c => c is >= '0' and <= '9');

    public static IEnumerable<ValidationResult> ValidateNewCard(
        string? cardNumber,
        string? cardHolderName,
        string? cardType,
        int? expiryMonth,
        int? expiryYear,
        string? cvv)
    {
        if (!IsValidCardNumber(cardNumber))
        {
            yield return new ValidationResult(
                $"Card number must contain {MinNumberLength} to {MaxNumberLength} digits",
                new[] { "CardNumber" });
        }

        if (string.IsNullOrWhiteSpace(cardHolderName))
        {
            yield return new ValidationResult(
                "Card holder name is required", new[] { "CardHolderName" });
        }
        else if (!Regex.IsMatch(cardHolderName.Trim(), @"^[A-Za-z\s.'-]+$"))
        {
            yield return new ValidationResult(
                "Name can contain letters only", new[] { "CardHolderName" });
        }

        if (!AllowedTypes.Contains(cardType))
        {
            yield return new ValidationResult(
                "Select Credit Card or Debit Card", new[] { "CardType" });
        }

        if (!expiryMonth.HasValue || expiryMonth.Value is < 1 or > 12 ||
            !expiryYear.HasValue || expiryYear.Value is < 1 or > 9999)
        {
            yield return new ValidationResult(
                "Enter a valid expiry date", new[] { "ExpiryMonth", "ExpiryYear" });
        }
        else
        {
            // A card is valid until the last day of its expiry month.
            var lastDay = new DateTime(
                expiryYear.Value,
                expiryMonth.Value,
                DateTime.DaysInMonth(expiryYear.Value, expiryMonth.Value));

            if (lastDay < DateTime.Today)
            {
                yield return new ValidationResult(
                    "This card has expired", new[] { "ExpiryYear" });
            }
        }

        if (string.IsNullOrWhiteSpace(cvv) || !Regex.IsMatch(cvv, @"^\d{3,4}$"))
        {
            yield return new ValidationResult(
                "CVV must be 3 or 4 digits", new[] { "Cvv" });
        }
    }
}
