using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class CausesController : AdminBaseController
{
    private readonly AppDbContext _db;
    private readonly IImageUploadService _images;

    public CausesController(AppDbContext db, IImageUploadService images)
    {
        _db = db;
        _images = images;
    }

    public async Task<IActionResult> Index()
    {
        var rows = await _db.Causes
            .OrderBy(c => c.Name)
            .Select(c => new AdminCauseRow
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                ImagePath = c.ImagePath,
                GoalAmount = c.GoalAmount,
                IsActive = c.IsActive,
                DonationCount = c.Donations.Count(),
                Total = c.Donations.Sum(d => (decimal?)d.Amount) ?? 0
            })
            .ToListAsync();

        return View(rows);
    }

    // ---------- Add ----------

    [HttpGet]
    public IActionResult Create() => View("Form", new CauseFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CauseFormViewModel model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        await CheckDuplicateAsync(model.Name, 0);

        if (!ModelState.IsValid)
            return View("Form", model);

        // The cover image is optional
        string? imagePath = null;
        if (model.CoverImage is { Length: > 0 })
        {
            var (path, error) = await _images.SaveAsync(model.CoverImage, "causes");
            if (error != null)
            {
                ModelState.AddModelError(nameof(model.CoverImage), error);
                return View("Form", model);
            }
            imagePath = path;
        }

        _db.Causes.Add(new Cause
        {
            Name = model.Name,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            GoalAmount = model.GoalAmount,
            ImagePath = imagePath,
            IsActive = model.IsActive
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Cause \"{model.Name}\" was added.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Edit ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var cause = await _db.Causes.FindAsync(id);
        if (cause == null)
            return NotFound();

        return View("Form", new CauseFormViewModel
        {
            Id = cause.Id,
            Name = cause.Name,
            Description = cause.Description,
            GoalAmount = cause.GoalAmount,
            IsActive = cause.IsActive,
            ExistingImagePath = cause.ImagePath
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CauseFormViewModel model)
    {
        var cause = await _db.Causes.FindAsync(model.Id);
        if (cause == null)
            return NotFound();

        model.ExistingImagePath = cause.ImagePath;   // so the preview survives a failed save
        model.Name = model.Name?.Trim() ?? string.Empty;
        await CheckDuplicateAsync(model.Name, model.Id);

        if (!ModelState.IsValid)
            return View("Form", model);

        // A new cover image is optional when editing
        string? oldImage = null;
        if (model.CoverImage is { Length: > 0 })
        {
            var (path, error) = await _images.SaveAsync(model.CoverImage, "causes");
            if (error != null)
            {
                ModelState.AddModelError(nameof(model.CoverImage), error);
                return View("Form", model);
            }
            oldImage = cause.ImagePath;
            cause.ImagePath = path;
        }

        // Copy only the editable fields onto the saved record
        cause.Name = model.Name;
        cause.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        cause.GoalAmount = model.GoalAmount;
        cause.IsActive = model.IsActive;
        await _db.SaveChangesAsync();

        _images.Delete(oldImage);   // remove the replaced image only after the save succeeded

        TempData["Success"] = $"Cause \"{cause.Name}\" was updated.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Activate / deactivate ----------

    // A deactivated cause disappears from the donation dropdowns but keeps its history
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var cause = await _db.Causes.FindAsync(id);
        if (cause == null)
            return NotFound();

        cause.IsActive = !cause.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{cause.Name}\" is now {(cause.IsActive ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Delete ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var cause = await _db.Causes.FindAsync(id);
        if (cause == null)
            return NotFound();

        // Donation history must never be lost, so a cause with donations cannot be deleted
        if (await _db.Donations.AnyAsync(d => d.CauseId == id))
        {
            TempData["Error"] = $"\"{cause.Name}\" already has donations, so it cannot be deleted. Deactivate it instead.";
            return RedirectToAction(nameof(Index), new { area = "Admin" });
        }

        var image = cause.ImagePath;
        _db.Causes.Remove(cause);
        await _db.SaveChangesAsync();
        _images.Delete(image);

        TempData["Success"] = $"Cause \"{cause.Name}\" was deleted.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // Two causes cannot share a name
    private async Task CheckDuplicateAsync(string name, int currentId)
    {
        var exists = await _db.Causes.AnyAsync(c => c.Name == name && c.Id != currentId);
        if (exists)
            ModelState.AddModelError(nameof(CauseFormViewModel.Name), "A cause with this name already exists");
    }
}