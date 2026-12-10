using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class PartnersController : AdminBaseController
{
    private readonly AppDbContext _db;
    private readonly IImageUploadService _images;

    public PartnersController(AppDbContext db, IImageUploadService images)
    {
        _db = db;
        _images = images;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _db.Partners.OrderBy(p => p.Name).ToListAsync());
    }

    // ---------- Add ----------

    [HttpGet]
    public IActionResult Create() => View("Form", new PartnerFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PartnerFormViewModel model)
    {
        if (!IsHttpUrl(model.WebsiteUrl))
            ModelState.AddModelError(nameof(model.WebsiteUrl), "The address must start with http:// or https://");
        if (model.Logo == null || model.Logo.Length == 0)
            ModelState.AddModelError(nameof(model.Logo), "Please choose a logo image");

        if (!ModelState.IsValid)
            return View("Form", model);

        var (path, error) = await _images.SaveAsync(model.Logo!, "partners");
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.Logo), error);
            return View("Form", model);
        }

        _db.Partners.Add(new Partner
        {
            Name = model.Name.Trim(),
            WebsiteUrl = string.IsNullOrWhiteSpace(model.WebsiteUrl) ? null : model.WebsiteUrl.Trim(),
            LogoPath = path,
            IsActive = model.IsActive
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Partner \"{model.Name.Trim()}\" was added.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Edit ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var partner = await _db.Partners.FindAsync(id);
        if (partner == null)
            return NotFound();

        return View("Form", new PartnerFormViewModel
        {
            Id = partner.Id,
            Name = partner.Name,
            WebsiteUrl = partner.WebsiteUrl,
            IsActive = partner.IsActive,
            ExistingLogoPath = partner.LogoPath
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PartnerFormViewModel model)
    {
        var partner = await _db.Partners.FindAsync(model.Id);
        if (partner == null)
            return NotFound();

        model.ExistingLogoPath = partner.LogoPath;   // so the preview survives a failed save

        if (!IsHttpUrl(model.WebsiteUrl))
            ModelState.AddModelError(nameof(model.WebsiteUrl), "The address must start with http:// or https://");
        if (!ModelState.IsValid)
            return View("Form", model);

        // A new logo is optional when editing
        string? oldLogo = null;
        if (model.Logo is { Length: > 0 })
        {
            var (path, error) = await _images.SaveAsync(model.Logo, "partners");
            if (error != null)
            {
                ModelState.AddModelError(nameof(model.Logo), error);
                return View("Form", model);
            }
            oldLogo = partner.LogoPath;
            partner.LogoPath = path;
        }

        partner.Name = model.Name.Trim();
        partner.WebsiteUrl = string.IsNullOrWhiteSpace(model.WebsiteUrl) ? null : model.WebsiteUrl.Trim();
        partner.IsActive = model.IsActive;
        await _db.SaveChangesAsync();

        _images.Delete(oldLogo);   // remove the replaced logo only after the save succeeded

        TempData["Success"] = $"Partner \"{partner.Name}\" was updated.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Show / hide ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var partner = await _db.Partners.FindAsync(id);
        if (partner == null)
            return NotFound();

        partner.IsActive = !partner.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{partner.Name}\" is now {(partner.IsActive ? "visible" : "hidden")} on the website.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Delete ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var partner = await _db.Partners.FindAsync(id);
        if (partner == null)
            return NotFound();

        var logo = partner.LogoPath;
        _db.Partners.Remove(partner);
        await _db.SaveChangesAsync();
        _images.Delete(logo);

        TempData["Success"] = $"Partner \"{partner.Name}\" was deleted.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // Empty is fine; otherwise only http and https links are accepted
    private static bool IsHttpUrl(string? url) =>
        string.IsNullOrWhiteSpace(url) ||
        (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
         (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));
}