using System.Security.Claims;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

[Area("Admin")]
public class AccountController : Controller
{
    private const string Scheme = "AdminScheme";

    private readonly AppDbContext _db;
    private readonly PasswordHasher<Member> _hasher = new();

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    // ---------- Login ----------

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        // Admins sign in with a separate cookie, so check that scheme explicitly
        // (User.IsInRole would look at the default, i.e. the member, scheme).
        var result = await HttpContext.AuthenticateAsync(Scheme);
        if (result.Succeeded && result.Principal?.IsInRole("Admin") == true)
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        // Only active accounts with the Admin role may log in here
        var admin = await _db.Members
            .FirstOrDefaultAsync(m => m.Email == email && m.Role == "Admin" && m.IsActive);

        var verified = admin != null &&
            _hasher.VerifyHashedPassword(admin, admin.PasswordHash, model.Password)
                != PasswordVerificationResult.Failed;

        if (!verified)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin!.Id.ToString()),
            new(ClaimTypes.Name, admin.FullName),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Role, "Admin")
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
        await HttpContext.SignInAsync(Scheme, principal,
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }

    // ---------- Logout ----------

    // The token in the logout form is generated while the admin principal is
    // set by the Authorize filter on the layout pages. The same scheme must be
    // evaluated on this POST too, otherwise antiforgery validation sees an
    // anonymous user and returns 400 instead of redirecting to the login page.
    [Authorize(AuthenticationSchemes = Scheme, Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(Scheme);
        return RedirectToAction(nameof(Login), new { area = "Admin" });
    }

    // ---------- Change password ----------

    [HttpGet]
    [Authorize(AuthenticationSchemes = Scheme, Roles = "Admin")]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(AuthenticationSchemes = Scheme, Roles = "Admin")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
            return Challenge(Scheme);

        var admin = await _db.Members.FindAsync(adminId);
        if (admin == null)
            return RedirectToAction(nameof(Login), new { area = "Admin" });

        var check = _hasher.VerifyHashedPassword(admin, admin.PasswordHash, model.CurrentPassword);
        if (check == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect");
            return View(model);
        }

        admin.PasswordHash = _hasher.HashPassword(admin, model.NewPassword);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your password has been changed.";
        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }
}