using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class ProgramsController : AdminBaseController
{
    private readonly AppDbContext _db;
    private readonly IImageUploadService _images;

    public ProgramsController(AppDbContext db, IImageUploadService images)
    {
        _db = db;
        _images = images;
    }

    public async Task<IActionResult> Index()
    {
        var rows = await _db.Programs
            .OrderByDescending(p => p.EventDate)
            .Select(p => new AdminProgramRow
            {
                Id = p.Id,
                Title = p.Title,
                Category = p.Category,
                EventDate = p.EventDate,
                Location = p.Location,
                ImagePath = p.ImagePath,
                InterestCount = _db.ProgramInterests.Count(i => i.ProgramId == p.Id)
            })
            .ToListAsync();

        return View(rows);
    }

    // ---------- Add ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Cities = await CityOptionsAsync();
        return View("Form", new ProgramFormViewModel { EventDate = DateTime.Today.AddDays(7) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProgramFormViewModel model)
    {
        ValidateCategory(model);
        if (!ModelState.IsValid)
        {
            ViewBag.Cities = await CityOptionsAsync(model.Location);
            return View("Form", model);
        }

        // The image is optional
        string? imagePath = null;
        if (model.Image is { Length: > 0 })
        {
            var (path, error) = await _images.SaveAsync(model.Image, "programs");
            if (error != null)
            {
                ModelState.AddModelError(nameof(model.Image), error);
                ViewBag.Cities = await CityOptionsAsync(model.Location);
                return View("Form", model);
            }
            imagePath = path;
        }

        _db.Programs.Add(new WelfareProgram
        {
            Title = model.Title.Trim(),
            Category = model.Category,
            Description = model.Description?.Trim(),
            Location = model.Location?.Trim(),
            EventDate = model.EventDate!.Value.Date,
            ImagePath = imagePath
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Program \"{model.Title.Trim()}\" was added.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Edit ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _db.Programs.FindAsync(id);
        if (p == null)
            return NotFound();

        ViewBag.Cities = await CityOptionsAsync(p.Location);
        return View("Form", new ProgramFormViewModel
        {
            Id = p.Id,
            Title = p.Title,
            Category = p.Category,
            Description = p.Description,
            Location = p.Location,
            EventDate = p.EventDate,
            ExistingImagePath = p.ImagePath
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProgramFormViewModel model)
    {
        var p = await _db.Programs.FindAsync(model.Id);
        if (p == null)
            return NotFound();

        model.ExistingImagePath = p.ImagePath;   // keeps the preview after a failed save

        ValidateCategory(model);
        if (!ModelState.IsValid)
        {
            ViewBag.Cities = await CityOptionsAsync(model.Location);
            return View("Form", model);
        }

        // A new image is optional when editing
        string? oldImage = null;
        if (model.Image is { Length: > 0 })
        {
            var (path, error) = await _images.SaveAsync(model.Image, "programs");
            if (error != null)
            {
                ModelState.AddModelError(nameof(model.Image), error);
                ViewBag.Cities = await CityOptionsAsync(model.Location);
                return View("Form", model);
            }
            oldImage = p.ImagePath;
            p.ImagePath = path;
        }

        p.Title = model.Title.Trim();
        p.Category = model.Category;
        p.Description = model.Description?.Trim();
        p.Location = model.Location?.Trim();
        p.EventDate = model.EventDate!.Value.Date;
        await _db.SaveChangesAsync();

        _images.Delete(oldImage);   // remove the replaced image only after the save worked

        TempData["Success"] = $"Program \"{p.Title}\" was updated.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Members who want to take part ----------

    public async Task<IActionResult> Interests(int id)
    {
        var program = await _db.Programs.FindAsync(id);
        if (program == null)
            return NotFound();

        var interests = await _db.ProgramInterests
            .Include(i => i.Member)
            .Where(i => i.ProgramId == id)
            .OrderByDescending(i => i.SubmittedOn)
            .ToListAsync();

        return View(new AdminProgramInterestsViewModel { Program = program, Interests = interests });
    }

    // ---------- Delete ----------

    // Also removes the members' "I want to take part" entries for this program
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await _db.Programs.FindAsync(id);
        if (p == null)
            return NotFound();

        var image = p.ImagePath;
        _db.Programs.Remove(p);
        await _db.SaveChangesAsync();
        _images.Delete(image);

        TempData["Success"] = $"Program \"{p.Title}\" was deleted.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // The category must be one of the fixed choices
    private void ValidateCategory(ProgramFormViewModel model)
    {
        if (!ProgramFormViewModel.Categories.Contains(model.Category))
            ModelState.AddModelError(nameof(model.Category), "Choose a category from the list");
    }

    // Master city list (managed by admin), plus the current value so editing never loses it.
    private async Task<List<SelectListItem>> CityOptionsAsync(string? current = null)
    {
        var master = await _db.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();

        return CityOptions.Build(master, new[] { current })
            .Select(city => new SelectListItem(city, city, string.Equals(city, current, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
}