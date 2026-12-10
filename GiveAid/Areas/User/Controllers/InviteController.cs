using System.Security.Claims;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Web.Areas.User.Controllers;

// Members invite friends to join the cause by email
[Area("User")]
[Authorize(AuthenticationSchemes = "UserScheme")]
public class InviteController : Controller
{
    private readonly IEmailService _email;

    public InviteController(IEmailService email)
    {
        _email = email;
    }

    [HttpGet]
    public IActionResult Index() => View(new InviteViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(InviteViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var inviterName = User.FindFirstValue(ClaimTypes.Name) ?? "A friend";
        var inviterEmail = User.FindFirstValue(ClaimTypes.Email);

        // Cannot invite yourself
        if (string.Equals(model.FriendEmail.Trim(), inviterEmail, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.FriendEmail), "Enter your friend's email, not your own");
            return View(model);
        }

        var registerUrl = Url.Action("Register", "Account", new { area = "User" }, Request.Scheme) ?? "/";

        var sent = await _email.SendAsync(
            model.FriendEmail.Trim(),
            model.FriendName.Trim(),
            $"{inviterName} invited you to join Give-AID",
            EmailTemplates.Invitation(model.FriendName.Trim(), inviterName, model.PersonalMessage, registerUrl),
            replyTo: inviterEmail);

        if (sent)
            TempData["Success"] = $"Your invitation was sent to {model.FriendName.Trim()}.";
        else
            TempData["Error"] = "We could not send the invitation right now. Please try again later.";

        return RedirectToAction(nameof(Index), new { area = "User" });
    }
}