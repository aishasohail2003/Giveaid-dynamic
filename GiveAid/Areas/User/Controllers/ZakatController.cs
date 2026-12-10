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

[Area("User")]
public class ZakatController : Controller
{
    private static readonly string[] AllowedCardTypes = { "Credit Card", "Debit Card" };

    private readonly AppDbContext _db;
    private readonly IEmailService _email;

    public ZakatController(AppDbContext db, IEmailService email)
    {
        _db = db;
        _email = email;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new ZakatPageViewModel { Causes = await LoadCausesAsync() };

        // Fill the Sadaqah form with the member's saved card.
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
        {
            var saved = await SavedCardLookup.ForMemberAsync(_db, memberId);
            ApplySavedCard(model.Sadaqah, saved);
        }

        return View(model);
    }

    // Sadaqah is paid directly on the Zakat page instead of being sent to the
    // Donate page. The form posts here and then shows the same thank-you receipt
    // page used by the standard donation flow.
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(AuthenticationSchemes = "UserScheme")]
    public async Task<IActionResult> GiveSadaqah(ZakatPageViewModel model)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId && m.IsActive);
        if (member == null)
            return Challenge("UserScheme");

        var sadaqah = model.Sadaqah;
        var saved = await SavedCardLookup.ForMemberAsync(_db, memberId);
        var useNewCard = sadaqah.UseNewCard || !saved.HasFullDetails;

        var cause = await _db.Causes.FirstOrDefaultAsync(c => c.Id == sadaqah.CauseId && c.IsActive);
        if (cause == null)
            ModelState.AddModelError("Sadaqah.CauseId", "Please select a valid cause");

        string holder, cardType, cardNumber, last4;
        int expiryMonth, expiryYear;

        if (useNewCard)
        {
            if (!AllowedCardTypes.Contains(sadaqah.CardType))
                ModelState.AddModelError("Sadaqah.CardType", "Select Credit Card or Debit Card");

            var digits = new string((sadaqah.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            holder = (sadaqah.CardHolderName ?? string.Empty).Trim();
            cardType = sadaqah.CardType ?? string.Empty;
            cardNumber = digits;
            last4 = digits.Length >= 4 ? digits[^4..] : string.Empty;
            expiryMonth = sadaqah.ExpiryMonth ?? 0;
            expiryYear = sadaqah.ExpiryYear ?? 0;
        }
        else
        {
            // The saved card is used, so its hidden fields are not posted.
            // Drop their empty validation entries and use the stored card.
            foreach (var key in new[]
                     {
                         "Sadaqah.CardType", "Sadaqah.CardHolderName", "Sadaqah.CardNumber",
                         "Sadaqah.ExpiryMonth", "Sadaqah.ExpiryYear", "Sadaqah.Cvv"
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
            sadaqah.CardHolderName = holder;
            sadaqah.CardType = cardType;
            sadaqah.CardNumber = cardNumber;
            sadaqah.ExpiryMonth = expiryMonth;
            sadaqah.ExpiryYear = expiryYear;
        }

        sadaqah.HasSavedCard = saved.HasFullDetails;
        if (saved.HasFullDetails)
        {
            sadaqah.SavedCardHolderName = saved.HolderName;
            sadaqah.SavedCardType = saved.CardType;
            sadaqah.SavedCardLast4 = saved.Last4;
        }

        if (!ModelState.IsValid)
        {
            sadaqah.Cvv = string.Empty;              // never send the CVV back to the browser
            model.Causes = await LoadCausesAsync();
            return View("Index", model);
        }

        // Dummy payment: the transaction is recorded as successful.
        // The card details are saved with the donation so they can be reused;
        // the CVV is never stored.
        var donation = new Donation
        {
            MemberId = member.Id,
            CauseId = cause!.Id,
            Amount = sadaqah.Amount!.Value,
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

        // Save the masked card summary too, so the QR express page keeps working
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

        // Go to the same thank-you receipt page used by the Donate page.
        return RedirectToAction("Success", "Donate", new { area = "User", id = donation.Id });
    }

    private static void ApplySavedCard(DonateViewModel sadaqah, SavedCardInfo saved)
    {
        sadaqah.HasSavedCard = saved.HasFullDetails;
        if (!saved.HasFullDetails) return;

        sadaqah.SavedCardHolderName = saved.HolderName;
        sadaqah.SavedCardType = saved.CardType;
        sadaqah.SavedCardLast4 = saved.Last4;

        sadaqah.CardHolderName = saved.HolderName ?? string.Empty;
        sadaqah.CardType = saved.CardType ?? "Credit Card";
        sadaqah.CardNumber = saved.CardNumber ?? string.Empty;
        sadaqah.ExpiryMonth = saved.ExpiryMonth;
        sadaqah.ExpiryYear = saved.ExpiryYear;
        sadaqah.UseNewCard = false;
    }

    private async Task<List<Cause>> LoadCausesAsync() =>
        await _db.Causes
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();
}
