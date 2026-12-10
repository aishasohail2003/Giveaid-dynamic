using System.Security.Claims;
using System.Security.Cryptography;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

// Only logged-in members can donate. Visitors are sent to the login page first.
[Area("User")]
[Authorize(AuthenticationSchemes = "UserScheme")]
public class DonateController : Controller
{
    private static readonly string[] AllowedCardTypes = { "Credit Card", "Debit Card" };

    private readonly AppDbContext _db;
    private readonly IEmailService _email;

    public DonateController(AppDbContext db, IEmailService email)
    {
        _db = db;
        _email = email;
    }

    // The home page widget sends causeId and amountRangeId, and Zakat calculator sends amount.
    // Only logged-in members may open the donation form. Visitors are sent to the login
    // page first, with the full donation URL kept as the return URL.
    [HttpGet]
    public async Task<IActionResult> Index(int? causeId, int? amountRangeId, decimal? amount = null)
    {
        var model = new DonateViewModel
        {
            CauseId = causeId,
            AmountRangeId = amountRangeId
        };

        await LoadListsAsync(model);

        // Reuse the member's most recent card (full number kept with the donation)
        // so returning donors only pick a cause and an amount.
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
        {
            var saved = await SavedCardLookup.ForMemberAsync(_db, memberId);
            if (saved.HasFullDetails)
            {
                model.HasSavedCard = true;
                model.SavedCardHolderName = saved.HolderName;
                model.SavedCardType = saved.CardType;
                model.SavedCardLast4 = saved.Last4;
                model.CardHolderName = saved.HolderName ?? string.Empty;
                model.CardType = saved.CardType ?? "Credit Card";
                model.CardNumber = saved.CardNumber ?? string.Empty;
                model.ExpiryMonth = saved.ExpiryMonth;
                model.ExpiryYear = saved.ExpiryYear;
            }
        }

        if (amount is >= 100 and <= 1000000)
        {
            model.Amount = Math.Round(amount.Value, 0);
        }
        else
        {
            // Suggest the lowest amount of the chosen range
            var range = model.AmountRanges.FirstOrDefault(r => r.Id == amountRangeId);
            if (range != null)
                model.Amount = range.MinAmount;
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(DonateViewModel model)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId && m.IsActive);
        if (member == null)
            return Challenge("UserScheme");

        var saved = await SavedCardLookup.ForMemberAsync(_db, memberId);
        var useNewCard = model.UseNewCard || !saved.HasFullDetails;

        // The cause must exist and be active
        var cause = await _db.Causes.FirstOrDefaultAsync(c => c.Id == model.CauseId && c.IsActive);
        if (cause == null)
            ModelState.AddModelError(nameof(model.CauseId), "Please select a valid cause");

        string holder, cardType, cardNumber, last4;
        int expiryMonth, expiryYear;

        if (useNewCard)
        {
            if (!AllowedCardTypes.Contains(model.CardType))
                ModelState.AddModelError(nameof(model.CardType), "Select Credit Card or Debit Card");

            var digits = new string((model.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            holder = (model.CardHolderName ?? string.Empty).Trim();
            cardType = model.CardType ?? string.Empty;
            cardNumber = digits;
            last4 = digits.Length >= 4 ? digits[^4..] : string.Empty;
            expiryMonth = model.ExpiryMonth ?? 0;
            expiryYear = model.ExpiryYear ?? 0;
        }
        else
        {
            // The saved card is in use, so the browser hides (and does not post)
            // the card fields. Drop their empty validation entries and use the
            // card stored with the member's latest donation.
            foreach (var key in new[]
                     {
                         nameof(model.CardType), nameof(model.CardHolderName),
                         nameof(model.CardNumber), nameof(model.ExpiryMonth),
                         nameof(model.ExpiryYear), nameof(model.Cvv)
                     })
            {
                ModelState.Remove(key);
            }

            holder = saved.HolderName ?? member.FullName;
            cardType = saved.CardType!;
            cardNumber = saved.CardNumber!;
            last4 = cardNumber.Length >= 4 ? cardNumber[^4..] : saved.Last4!;
            expiryMonth = saved.ExpiryMonth!.Value;
            expiryYear = saved.ExpiryYear!.Value;

            // Keep the card fields filled if the form is shown again with an error.
            model.CardHolderName = holder;
            model.CardType = cardType;
            model.CardNumber = cardNumber;
            model.ExpiryMonth = expiryMonth;
            model.ExpiryYear = expiryYear;
        }

        model.HasSavedCard = saved.HasFullDetails;
        if (saved.HasFullDetails)
        {
            model.SavedCardHolderName = saved.HolderName;
            model.SavedCardType = saved.CardType;
            model.SavedCardLast4 = saved.Last4;
        }

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(model);
            return View(model);
        }

        // Dummy payment: the transaction is recorded as successful.
        // The card details are saved with the donation so they can be reused;
        // the CVV is never stored.
        var donation = new Donation
        {
            MemberId = member.Id,
            CauseId = cause!.Id,
            Amount = model.Amount!.Value,
            CardHolderName = holder,
            CardType = cardType,
            CardNumber = cardNumber,
            ExpiryMonth = expiryMonth,
            ExpiryYear = expiryYear,
            CardLast4 = last4,
            TransactionRef = $"GA-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetInt32(100000, 1000000)}",
            Status = "Success",
            DonatedOn = DateTime.Now
        };

        _db.Donations.Add(donation);

        // Save masked card summary on the member so future QR code scans skip re-entering card details
        member.SavedCardHolderName = holder;
        member.SavedCardType = cardType;
        member.SavedCardLast4 = last4;
        if (string.IsNullOrWhiteSpace(member.DonorCode))
            member.DonorCode = DonorCodeGenerator.NewCode();

        await _db.SaveChangesAsync();

        // Receipt email (a mail failure does not undo the donation)
        var name = User.FindFirstValue(ClaimTypes.Name) ?? member.FullName;
        var emailAddress = User.FindFirstValue(ClaimTypes.Email) ?? member.Email;
        if (!string.IsNullOrEmpty(emailAddress))
        {
            await _email.SendAsync(emailAddress, name, "Your Give-AID donation receipt",
                EmailTemplates.DonationReceipt(name, donation.Amount, cause.Name,
                    donation.TransactionRef, donation.DonatedOn, donation.CardLast4));
        }

        return RedirectToAction(nameof(Success), new { area = "User", id = donation.Id });
    }

    // Short link inside every member's QR code: /d/{code}
    // Lets the donor pick a cause and enter an amount without re-entering card info.
    // Only logged-in members can donate; a visitor who scans the code is sent to login.
    [HttpGet]
    public async Task<IActionResult> Quick(string code, int? causeId = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            return RedirectToAction(nameof(Index), new { area = "User" });

        // Backward compatibility: numeric code acts as a cause shortcut
        if (int.TryParse(code, out var numericCauseId) &&
            await _db.Causes.AnyAsync(c => c.Id == numericCauseId && c.IsActive))
        {
            return RedirectToAction(nameof(Index), new { area = "User", causeId = numericCauseId });
        }

        var trimmedCode = code.Trim();

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        // A QR pass belongs to one member. Always use the logged-in member's own
        // details so another account's saved card can never be used by mistake.
        var member = await _db.Members
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == memberId && m.IsActive);

        if (member == null)
            return Challenge("UserScheme");

        if (!string.Equals(member.DonorCode, trimmedCode, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "That QR pass belongs to a different donor account. Please use the standard donation form.";
            return RedirectToAction(nameof(Index), new { area = "User", causeId });
        }

        var saved = await SavedCardLookup.ForMemberAsync(_db, memberId);
        var model = new QuickDonateViewModel
        {
            DonorCode = member.DonorCode!,
            DonorName = member.FullName,
            HasSavedCard = saved.HasCard,
            SavedCardHolderName = saved.HolderName,
            SavedCardType = saved.CardType,
            SavedCardLast4 = saved.Last4,
            CauseId = causeId ?? saved.LastCauseId
        };

        await LoadQuickListsAsync(model);
        model.CauseId ??= model.Causes.FirstOrDefault()?.Id;

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Quick(QuickDonateViewModel model)
    {
        var trimmedCode = (model.DonorCode ?? string.Empty).Trim();

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        // Use the logged-in member's own profile and card, never the saved card
        // of whichever account happens to own the scanned QR code.
        var member = await _db.Members
            .FirstOrDefaultAsync(m => m.Id == memberId && m.IsActive);

        if (member == null)
            return Challenge("UserScheme");

        if (!string.Equals(member.DonorCode, trimmedCode, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "That QR pass belongs to a different donor account. Please use the standard donation form.";
            return RedirectToAction(nameof(Index), new { area = "User", causeId = model.CauseId });
        }

        var saved = await SavedCardLookup.ForMemberAsync(_db, memberId);
        model.DonorCode = member.DonorCode!;
        model.DonorName = member.FullName;
        model.HasSavedCard = saved.HasCard;
        model.SavedCardHolderName = saved.HolderName;
        model.SavedCardType = saved.CardType;
        model.SavedCardLast4 = saved.Last4;

        // A saved card is the default. If the member chooses a different card
        // (or has no saved card yet), validate and use the card they entered.
        var useNewCard = model.UseNewCard || !saved.HasCard;
        string? holder, cardType, cardNumber, last4;
        int? expiryMonth, expiryYear;

        if (useNewCard)
        {
            foreach (var result in CardRules.ValidateNewCard(
                         model.CardNumber, model.CardHolderName, model.CardType,
                         model.ExpiryMonth, model.ExpiryYear, model.Cvv))
            {
                var field = result.MemberNames.FirstOrDefault() ?? string.Empty;
                ModelState.AddModelError(field, result.ErrorMessage ?? "Enter valid card details");
            }

            holder = model.CardHolderName?.Trim();
            cardType = model.CardType;
            cardNumber = CardRules.IsValidCardNumber(model.CardNumber)
                ? new string(model.CardNumber!.Where(char.IsDigit).ToArray())
                : null;
            last4 = cardNumber is { Length: >= 4 } ? cardNumber[^4..] : null;
            expiryMonth = model.ExpiryMonth;
            expiryYear = model.ExpiryYear;
            model.UseNewCard = true;
        }
        else
        {
            holder = saved.HolderName;
            cardType = saved.CardType;
            last4 = saved.Last4;
            cardNumber = saved.CardNumber;
            expiryMonth = saved.ExpiryMonth;
            expiryYear = saved.ExpiryYear;
        }

        var cause = await _db.Causes.FirstOrDefaultAsync(c => c.Id == model.CauseId && c.IsActive);
        if (cause == null)
            ModelState.AddModelError(nameof(model.CauseId), "Please select a valid cause");

        if (!ModelState.IsValid)
        {
            await LoadQuickListsAsync(model);
            return View(model);
        }

        var donation = new Donation
        {
            MemberId = member.Id,
            CauseId = cause!.Id,
            Amount = model.Amount!.Value,
            CardHolderName = holder!,
            CardType = cardType!,
            CardNumber = cardNumber,
            ExpiryMonth = expiryMonth,
            ExpiryYear = expiryYear,
            CardLast4 = last4!,
            TransactionRef = $"GA-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetInt32(100000, 1000000)}",
            Status = "Success",
            DonatedOn = DateTime.Now
        };

        _db.Donations.Add(donation);

        // Save the card that was actually used so the next QR donation shows
        // the member's newest card instead of an old fixed number.
        member.SavedCardHolderName = holder;
        member.SavedCardType = cardType;
        member.SavedCardLast4 = last4;

        await _db.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(member.Email))
        {
            await _email.SendAsync(member.Email, member.FullName, "Your Give-AID donation receipt",
                EmailTemplates.DonationReceipt(member.FullName, donation.Amount, cause.Name,
                    donation.TransactionRef, donation.DonatedOn, donation.CardLast4));
        }

        return RedirectToAction(nameof(QuickSuccess), new { area = "User", id = donation.Id, code = member.DonorCode });
    }

    // Thank-you receipt shown right after a QR scan donation (works even when scanned from a phone without login cookie)
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> QuickSuccess(int id, string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return NotFound();

        var donation = await _db.Donations
            .AsNoTracking()
            .Include(d => d.Cause)
            .Include(d => d.Member)
            .FirstOrDefaultAsync(d => d.Id == id && d.Member != null && d.Member.DonorCode == code && d.Member.IsActive);

        if (donation == null)
            return NotFound();

        return View(donation);
    }

    // Thank-you page. Members can only see their own donations.
    public async Task<IActionResult> Success(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        var donation = await _db.Donations
            .Include(d => d.Cause)
            .FirstOrDefaultAsync(d => d.Id == id && d.MemberId == memberId);

        if (donation == null)
            return NotFound();

        return View(donation);
    }

    // Fills the dropdown lists on the form
    private async Task LoadListsAsync(DonateViewModel model)
    {
        model.Causes = await _db.Causes.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        model.AmountRanges = await _db.AmountRanges.OrderBy(a => a.SortOrder).ToListAsync();
    }

    private async Task LoadQuickListsAsync(QuickDonateViewModel model)
    {
        model.Causes = await _db.Causes.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        model.AmountRanges = await _db.AmountRanges.OrderBy(a => a.SortOrder).ToListAsync();
    }
}