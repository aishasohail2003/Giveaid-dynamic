using GiveAid.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Services;

// The card a member used most recently, ready to be shown back on the donation
// forms. HasFullDetails is true only when the saved donation contains the full
// number and a still-valid expiry, which is what one-click giving needs.
public sealed record SavedCardInfo(
    bool HasCard,
    bool HasFullDetails,
    string? HolderName,
    string? CardType,
    string? Last4,
    string? CardNumber,
    int? ExpiryMonth,
    int? ExpiryYear,
    int? LastCauseId);

public static class SavedCardLookup
{
    public static async Task<SavedCardInfo> ForMemberAsync(AppDbContext db, int memberId)
    {
        // The newest successful donation supplies the card. Older rows may only
        // have the last four digits, so keep them as a masked fallback.
        var latest = await db.Donations
            .AsNoTracking()
            .Where(d => d.MemberId == memberId && d.Status == "Success" && d.CardLast4 != "")
            .OrderByDescending(d => d.DonatedOn)
            .Select(d => new
            {
                d.CardHolderName,
                d.CardType,
                d.CardLast4,
                d.CardNumber,
                d.ExpiryMonth,
                d.ExpiryYear,
                d.CauseId
            })
            .FirstOrDefaultAsync();

        if (latest is not null &&
            !string.IsNullOrWhiteSpace(latest.CardNumber) &&
            IsUsable(latest.CardNumber, latest.ExpiryMonth, latest.ExpiryYear))
        {
            return new SavedCardInfo(
                true,
                true,
                latest.CardHolderName,
                latest.CardType,
                latest.CardLast4,
                latest.CardNumber,
                latest.ExpiryMonth,
                latest.ExpiryYear,
                latest.CauseId);
        }

        var member = await db.Members
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member is not null &&
            !string.IsNullOrWhiteSpace(member.SavedCardLast4) &&
            !string.IsNullOrWhiteSpace(member.SavedCardType))
        {
            return new SavedCardInfo(
                true,
                false,
                string.IsNullOrWhiteSpace(member.SavedCardHolderName)
                    ? member.FullName
                    : member.SavedCardHolderName,
                member.SavedCardType,
                member.SavedCardLast4,
                null,
                null,
                null,
                latest?.CauseId);
        }

        return new SavedCardInfo(false, false, null, null, null, null, null, null, latest?.CauseId);
    }

    // A card is valid until the last day of its expiry month.
    private static bool IsUsable(string cardNumber, int? month, int? year)
    {
        if (cardNumber.Length is < 13 or > 19) return false;
        if (month is not (>= 1 and <= 12) || year is null or < 1 or > 9999) return false;

        var lastDay = new DateTime(year.Value, month.Value, DateTime.DaysInMonth(year.Value, month.Value));
        return lastDay >= DateTime.Today;
    }
}
