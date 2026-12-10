using System.Security.Claims;
using System.Text.Json;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
public class AccountController : Controller
{
    // Cookie scheme for the public site (Admin uses a different one)
    private const string Scheme = "UserScheme";

    // Registration stays in the session until the emailed code is confirmed.
    private const string PendingKey = "PendingRegistration";
    private const int CodeMinutes = 10;
    private const int ResendCooldownSeconds = 60;
    private const int MaxAttempts = 5;
    private const int MaxResends = 3;

    // A password reset stays in the session until the emailed code is confirmed.
    private const string ResetKey = "PendingPasswordReset";
    private const int ResetCodeMinutes = 10;

    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly IQrCodeService _qr;
    private readonly IReceiptPdfService _receipt;
    private readonly PasswordHasher<Member> _hasher = new();

    public AccountController(AppDbContext db, IEmailService email, IQrCodeService qr,
        IReceiptPdfService receipt)
    {
        _db = db;
        _email = email;
        _qr = qr;
        _receipt = receipt;
    }

    // ---------- Register: step 1 � send a code to the address on the form ----------

    [HttpGet]
    public async Task<IActionResult> Register(string? returnUrl = null)
    {
        if ((await HttpContext.AuthenticateAsync(Scheme)).Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Dashboard", new { area = "User" });
        }

        ClearPending();
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        // Each email can register only once, whether the account is new or pending.
        if (await _db.Members.AnyAsync(m => m.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "This email is already registered");
            return View(model);
        }

        var code = VerificationCodes.NewCode();
        var salt = VerificationCodes.NewSalt();
        var pending = new PendingRegistration
        {
            FullName = model.FullName.Trim(),
            Email = email,
            PasswordHash = _hasher.HashPassword(new Member(), model.Password),
            Phone = model.Phone.Trim(),
            City = model.City?.Trim(),
            Occupation = model.Occupation?.Trim(),
            ReturnUrl = model.ReturnUrl,
            Organization = model.Organization?.Trim(),
            CodeSalt = salt,
            CodeHash = VerificationCodes.Hash(code, salt),
            ExpiresUtc = DateTime.UtcNow.AddMinutes(CodeMinutes),
            LastSentUtc = DateTime.UtcNow
        };

        // The code must reach the address the visitor typed in the form, otherwise
        // registration cannot continue. Nothing is written to Members yet.
        if (!await SendCodeAsync(pending, code))
        {
            ModelState.AddModelError(string.Empty,
                "We could not send the verification email right now. Please try again later or contact support.");
            return View(model);
        }

        SavePending(pending);
        TempData["Success"] = "We sent a 6-digit verification code to your email address.";
        return RedirectToAction(nameof(VerifyEmail), new { area = "User" });
    }

    // ---------- Register: step 2 � confirm the code and create the account ----------

    [HttpGet]
    public IActionResult VerifyEmail()
    {
        var pending = GetPending();
        if (pending == null)
            return RedirectToAction(nameof(Register), new { area = "User" });

        return VerifyView(pending);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
    {
        var pending = GetPending();
        if (pending == null)
            return RedirectToAction(nameof(Register), new { area = "User" });

        if (!ModelState.IsValid)
            return VerifyView(pending);

        if (pending.ExpiresUtc <= DateTime.UtcNow)
        {
            ClearPending();
            TempData["Error"] = "The verification code expired. Please register again.";
            return RedirectToAction(nameof(Register), new { area = "User" });
        }

        if (pending.Attempts >= MaxAttempts)
        {
            ClearPending();
            TempData["Error"] = "Too many incorrect attempts. Please register again.";
            return RedirectToAction(nameof(Register), new { area = "User" });
        }

        // Ignore spaces/hyphens people sometimes copy along with the code from email.
        var enteredCode = new string(model.Code.Where(char.IsDigit).ToArray());
        if (!VerificationCodes.Matches(enteredCode, pending.CodeSalt, pending.CodeHash))
        {
            pending.Attempts++;
            SavePending(pending);
            ModelState.AddModelError(nameof(model.Code),
                $"That code is not correct. Use the newest code sent to {VerificationCodes.MaskEmail(pending.Email)}, " +
                "or press \"Resend code\" and try the new one.");
            return VerifyView(pending);
        }

        // Confirmed: now the account is created and the success email goes out.
        var member = new Member
        {
            FullName = pending.FullName,
            Email = pending.Email,
            PasswordHash = pending.PasswordHash,
            Phone = pending.Phone,
            City = pending.City,
            Occupation = pending.Occupation,
            Organization = pending.Organization,
            Role = "User",
            DonorCode = DonorCodeGenerator.NewCode()
        };

        try
        {
            _db.Members.Add(member);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (await _db.Members.AnyAsync(m => m.Email == pending.Email))
            {
                ClearPending();
                TempData["Error"] = "This email was registered while you were verifying it. Please log in instead.";
                return RedirectToAction(nameof(Login), new { area = "User" });
            }

            throw;
        }

        var siteUrl = Url.Action("Index", "Home", new { area = "User" }, Request.Scheme) ?? "/";
        var loginUrl = Url.Action("Login", "Account", new { area = "User" }, Request.Scheme) ?? siteUrl;
        // A mail failure must not undo a successfully created account.
        await _email.SendAsync(member.Email, member.FullName,
            "Registration successful",
            EmailTemplates.RegistrationSuccess(member.FullName, member.Email, siteUrl, loginUrl));

        var returnUrl = pending.ReturnUrl;
        ClearPending();
        await SignInAsync(member, Scheme, isPersistent: false, role: "User");
        TempData["Success"] = "Your email is verified and your account is ready. Welcome to Give-AID!";
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction("Index", "Dashboard", new { area = "User" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendCode()
    {
        var pending = GetPending();
        if (pending == null)
            return RedirectToAction(nameof(Register), new { area = "User" });

        var remaining = pending.LastSentUtc.AddSeconds(ResendCooldownSeconds) - DateTime.UtcNow;
        if (remaining > TimeSpan.Zero)
        {
            TempData["Error"] = $"Please wait {Math.Ceiling(remaining.TotalSeconds)} seconds before requesting another code.";
            return RedirectToAction(nameof(VerifyEmail), new { area = "User" });
        }

        if (pending.ResendCount >= MaxResends)
        {
            ClearPending();
            TempData["Error"] = "Too many codes were requested. Please start the registration again.";
            return RedirectToAction(nameof(Register), new { area = "User" });
        }

        var code = VerificationCodes.NewCode();
        var salt = VerificationCodes.NewSalt();
        pending.CodeSalt = salt;
        pending.CodeHash = VerificationCodes.Hash(code, salt);
        pending.ExpiresUtc = DateTime.UtcNow.AddMinutes(CodeMinutes);
        pending.LastSentUtc = DateTime.UtcNow;
        pending.ResendCount++;
        pending.Attempts = 0;   // a fresh code gets a fresh set of attempts

        if (!await SendCodeAsync(pending, code))
        {
            TempData["Error"] = "We could not send a new code. Please try again later.";
            return RedirectToAction(nameof(VerifyEmail), new { area = "User" });
        }

        SavePending(pending);
        TempData["Success"] = "A new verification code has been sent.";
        return RedirectToAction(nameof(VerifyEmail), new { area = "User" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CancelRegistration()
    {
        ClearPending();
        TempData["Success"] = "Registration cancelled. You can start again whenever you like.";
        return RedirectToAction(nameof(Register), new { area = "User" });
    }

    // ---------- Login ----------

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if ((await HttpContext.AuthenticateAsync(Scheme)).Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Dashboard", new { area = "User" });
        }

        // Someone already signed in at /Admin/Account/Login belongs in the admin panel.
        var adminSession = await HttpContext.AuthenticateAsync("AdminScheme");
        if (adminSession.Succeeded && adminSession.Principal?.IsInRole("Admin") == true)
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        // Sent here from a protected page (for example Donate): explain why.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            ViewData["SignInNotice"] = "Please sign in to continue.";

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        // Admin credentials typed on this form open the admin dashboard;
        // member credentials open the member dashboard.
        var admin = await _db.Members
            .FirstOrDefaultAsync(m => m.Email == email && m.Role == "Admin" && m.IsActive);
        if (admin != null && PasswordsMatch(admin, model.Password))
        {
            await SignInAsync(admin, "AdminScheme", model.RememberMe, "Admin");
            TempData["Success"] = $"Welcome back, {admin.FullName}.";
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        var member = await _db.Members
            .FirstOrDefaultAsync(m => m.Email == email && m.Role == "User" && m.IsActive);
        if (member == null || !PasswordsMatch(member, model.Password))
        {
            // One generic message for every failure: email existence stays private.
            ModelState.AddModelError(string.Empty, "Invalid email or password");
            return View(model);
        }

        await SignInAsync(member, Scheme, model.RememberMe, "User");
        TempData["Success"] = $"Welcome back, {member.FullName}.";

        // Only follow local return URLs (prevents open-redirect attacks)
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectToAction("Index", "Dashboard", new { area = "User" });
    }

    // ---------- Forgot password: step 1 - ask for the account email ----------

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        ClearPendingReset();
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        // Only active member accounts can be reset. Unknown or inactive addresses
        // get the same reply, so the form cannot be used to discover real accounts.
        var member = await _db.Members
            .FirstOrDefaultAsync(m => m.Email == email && m.Role == "User" && m.IsActive);

        if (member == null)
        {
            TempData["Success"] = "If an account exists for that email, we've sent a 6-digit reset code. Check your inbox and spam folder.";
            return View(new ForgotPasswordViewModel());
        }

        var code = VerificationCodes.NewCode();
        var salt = VerificationCodes.NewSalt();
        var pending = new PendingPasswordReset
        {
            MemberId = member.Id,
            Email = member.Email,
            FullName = member.FullName,
            CodeSalt = salt,
            CodeHash = VerificationCodes.Hash(code, salt),
            ExpiresUtc = DateTime.UtcNow.AddMinutes(ResetCodeMinutes),
            LastSentUtc = DateTime.UtcNow
        };

        if (!await _email.SendAsync(member.Email, member.FullName,
                "Reset your Give-AID password",
                EmailTemplates.PasswordResetCode(member.FullName, code, ResetCodeMinutes)))
        {
            ModelState.AddModelError(string.Empty,
                "We could not send the reset email right now. Please try again later or contact support.");
            return View(model);
        }

        SavePendingReset(pending);
        TempData["Success"] = "We sent a 6-digit reset code to your email address.";
        return RedirectToAction(nameof(ResetPassword), new { area = "User" });
    }

    // ---------- Forgot password: step 2 - confirm the code and choose a new password ----------

    [HttpGet]
    public IActionResult ResetPassword()
    {
        var pending = GetPendingReset();
        if (pending == null)
        {
            TempData["Error"] = "Your reset request has expired. Please request a new code.";
            return RedirectToAction(nameof(ForgotPassword), new { area = "User" });
        }

        return ResetView(pending);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        var pending = GetPendingReset();
        if (pending == null)
        {
            TempData["Error"] = "Your reset request has expired. Please request a new code.";
            return RedirectToAction(nameof(ForgotPassword), new { area = "User" });
        }

        if (!ModelState.IsValid)
            return ResetView(pending, model);

        if (pending.ExpiresUtc <= DateTime.UtcNow)
        {
            ClearPendingReset();
            TempData["Error"] = "The reset code expired. Please request a new one.";
            return RedirectToAction(nameof(ForgotPassword), new { area = "User" });
        }

        if (pending.Attempts >= MaxAttempts)
        {
            ClearPendingReset();
            TempData["Error"] = "Too many incorrect attempts. Please request a new code.";
            return RedirectToAction(nameof(ForgotPassword), new { area = "User" });
        }

        // Ignore spaces/hyphens people sometimes copy along with the code from email.
        var enteredCode = new string(model.Code.Where(char.IsDigit).ToArray());
        if (!VerificationCodes.Matches(enteredCode, pending.CodeSalt, pending.CodeHash))
        {
            pending.Attempts++;
            SavePendingReset(pending);
            ModelState.AddModelError(nameof(model.Code),
                $"That code is not correct. Use the newest code sent to {VerificationCodes.MaskEmail(pending.Email)}.");
            return ResetView(pending, model);
        }

        var member = await _db.Members
            .FirstOrDefaultAsync(m => m.Id == pending.MemberId && m.IsActive);
        if (member == null)
        {
            ClearPendingReset();
            TempData["Error"] = "This account is no longer available. Please contact support.";
            return RedirectToAction(nameof(Login), new { area = "User" });
        }

        member.PasswordHash = _hasher.HashPassword(member, model.NewPassword);
        await _db.SaveChangesAsync();
        ClearPendingReset();

        // Confirm the change by email. A mail failure must not undo the new password.
        var loginUrl = Url.Action("Login", "Account", new { area = "User" }, Request.Scheme) ?? "/";
        await _email.SendAsync(member.Email, member.FullName,
            "Your Give-AID password was changed",
            EmailTemplates.PasswordChanged(member.FullName, DateTime.Now, loginUrl));

        TempData["Success"] = "Your password has been reset. You can now sign in with your new password.";
        return RedirectToAction(nameof(Login), new { area = "User" });
    }

    // ---------- Change password (while signed in) ----------

    [Authorize(AuthenticationSchemes = Scheme)]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize(AuthenticationSchemes = Scheme)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge(Scheme);

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId && m.IsActive);
        if (member == null)
            return Challenge(Scheme);

        if (!PasswordsMatch(member, model.CurrentPassword))
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "The current password is not correct.");
            return View(model);
        }

        member.PasswordHash = _hasher.HashPassword(member, model.NewPassword);
        await _db.SaveChangesAsync();

        // Confirm the change by email. A mail failure must not undo the new password.
        var loginUrl = Url.Action("Login", "Account", new { area = "User" }, Request.Scheme) ?? "/";
        await _email.SendAsync(member.Email, member.FullName,
            "Your Give-AID password was changed",
            EmailTemplates.PasswordChanged(member.FullName, DateTime.Now, loginUrl));

        TempData["Success"] = "Your password has been changed. We've emailed you a confirmation.";
        return RedirectToAction("Index", "Dashboard", new { area = "User" });
    }

    // ---------- Logout ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(Scheme);
        // Also clear an admin cookie if one was created from this login form.
        await HttpContext.SignOutAsync("AdminScheme");
        return RedirectToAction("Index", "Home", new { area = "User" });
    }

    // ---------- My donations ----------

    [Authorize(AuthenticationSchemes = Scheme)]
    public async Task<IActionResult> MyDonations()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge(Scheme);

        var donations = await _db.Donations
            .Include(d => d.Cause)
            .Where(d => d.MemberId == memberId)
            .OrderByDescending(d => d.DonatedOn)
            .ToListAsync();

        return View(donations);
    }

    // ---------- Donation receipt (PDF) ----------

    [Authorize(AuthenticationSchemes = Scheme)]
    [HttpGet]
    public async Task<IActionResult> DownloadReceipt(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge(Scheme);

        // Only the owner of the donation may download its receipt.
        var donation = await _db.Donations
            .AsNoTracking()
            .Include(d => d.Cause)
            .Include(d => d.Member)
            .FirstOrDefaultAsync(d => d.Id == id && d.MemberId == memberId);

        if (donation == null)
            return NotFound();

        var pdf = _receipt.Generate(donation);
        var fileName = $"GiveAid-Receipt-{donation.TransactionRef}.pdf";
        return File(pdf, "application/pdf", fileName);
    }

    // ---------- Personal QR Code Pass ----------

    [Authorize(AuthenticationSchemes = Scheme)]
    [HttpGet]
    public async Task<IActionResult> MyQrCode()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge(Scheme);

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null)
            return Challenge(Scheme);

        if (string.IsNullOrWhiteSpace(member.DonorCode))
        {
            member.DonorCode = DonorCodeGenerator.NewCode();
            await _db.SaveChangesAsync();
        }

        var quickUrl = Url.RouteUrl("quickdonate", new { code = member.DonorCode }, Request.Scheme)
            ?? $"/d/{member.DonorCode}";

        var lastCard = await _db.Donations
            .AsNoTracking()
            .Where(d => d.MemberId == memberId && d.Status == "Success")
            .OrderByDescending(d => d.DonatedOn)
            .Select(d => new { d.CardType, d.CardLast4 })
            .FirstOrDefaultAsync();

        var cardType = !string.IsNullOrWhiteSpace(member.SavedCardType) ? member.SavedCardType : lastCard?.CardType;
        var cardLast4 = !string.IsNullOrWhiteSpace(member.SavedCardLast4) ? member.SavedCardLast4 : lastCard?.CardLast4;

        return View(new MyQrCodeViewModel
        {
            FullName = member.FullName,
            DonorCode = member.DonorCode,
            QuickDonateUrl = quickUrl,
            QrCodeSvg = _qr.GenerateSvg(quickUrl, 7),
            HasSavedCard = !string.IsNullOrWhiteSpace(cardLast4),
            SavedCardType = cardType,
            SavedCardLast4 = cardLast4
        });
    }

    [Authorize(AuthenticationSchemes = Scheme)]
    [HttpGet]
    public async Task<IActionResult> QrCodeDownload()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge(Scheme);

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null)
            return Challenge(Scheme);

        if (string.IsNullOrWhiteSpace(member.DonorCode))
        {
            member.DonorCode = DonorCodeGenerator.NewCode();
            await _db.SaveChangesAsync();
        }

        var quickUrl = Url.RouteUrl("quickdonate", new { code = member.DonorCode }, Request.Scheme)
            ?? $"/d/{member.DonorCode}";
        var png = _qr.GeneratePng(quickUrl, 12);

        return File(png, "image/png", $"giveaid-qr-{member.DonorCode}.png");
    }

    [Authorize(AuthenticationSchemes = Scheme)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegenerateQrCode()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge(Scheme);

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null)
            return Challenge(Scheme);

        member.DonorCode = DonorCodeGenerator.NewCode();
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your personal QR code has been refreshed. Previous links are now deactivated.";
        return RedirectToAction(nameof(MyQrCode), new { area = "User" });
    }

    // ---------- Helpers ----------

    private Task<bool> SendCodeAsync(PendingRegistration pending, string code) =>
        _email.SendAsync(pending.Email, pending.FullName,
            "Verify your email address",
            EmailTemplates.VerificationCode(pending.FullName, code, CodeMinutes));

    private PendingRegistration? GetPending()
    {
        var json = HttpContext.Session.GetString(PendingKey);
        return string.IsNullOrEmpty(json)
            ? null
            : JsonSerializer.Deserialize<PendingRegistration>(json);
    }

    private void SavePending(PendingRegistration pending) =>
        HttpContext.Session.SetString(PendingKey, JsonSerializer.Serialize(pending));

    private void ClearPending() => HttpContext.Session.Remove(PendingKey);

    private PendingPasswordReset? GetPendingReset()
    {
        var json = HttpContext.Session.GetString(ResetKey);
        return string.IsNullOrEmpty(json)
            ? null
            : JsonSerializer.Deserialize<PendingPasswordReset>(json);
    }

    private void SavePendingReset(PendingPasswordReset pending) =>
        HttpContext.Session.SetString(ResetKey, JsonSerializer.Serialize(pending));

    private void ClearPendingReset() => HttpContext.Session.Remove(ResetKey);

    private IActionResult ResetView(PendingPasswordReset pending, ResetPasswordViewModel? model = null)
    {
        model ??= new ResetPasswordViewModel();
        model.MaskedEmail = VerificationCodes.MaskEmail(pending.Email);
        return View(model);
    }

    private IActionResult VerifyView(PendingRegistration pending) => View(VerifyModel(pending));

    private static VerifyEmailViewModel VerifyModel(PendingRegistration pending)
    {
        var wait = pending.LastSentUtc.AddSeconds(ResendCooldownSeconds) - DateTime.UtcNow;
        return new VerifyEmailViewModel
        {
            MaskedEmail = VerificationCodes.MaskEmail(pending.Email),
            ResendWaitSeconds = Math.Max(0, (int)Math.Ceiling(wait.TotalSeconds))
        };
    }

    private bool PasswordsMatch(Member member, string password) =>
        _hasher.VerifyHashedPassword(member, member.PasswordHash, password)
            != PasswordVerificationResult.Failed;

    // Builds the login cookie for either a member or an administrator
    private async Task SignInAsync(Member member, string scheme, bool isPersistent, string role)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, member.Id.ToString()),
            new(ClaimTypes.Name, member.FullName),
            new(ClaimTypes.Email, member.Email),
            new(ClaimTypes.Role, role)
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, scheme));
        await HttpContext.SignInAsync(scheme, principal,
            new AuthenticationProperties { IsPersistent = isPersistent });
    }
}
