using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class GalleryController : AdminBaseController
{
    private const int MaxPerUpload = 10;

    private readonly AppDbContext _db;
    private readonly IImageUploadService _images;

    public GalleryController(AppDbContext db, IImageUploadService images)
    {
        _db = db;
        _images = images;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _db.GalleryImages.OrderByDescending(g => g.UploadedOn).ToListAsync());
    }

    [HttpGet]
    public IActionResult Upload() => View();

    // Several photos at once. Photos that fail validation are skipped and reported.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(List<IFormFile> photos, string? titlePrefix)
    {
        photos = photos?.Where(f => f.Length > 0).ToList() ?? new List<IFormFile>();

        if (photos.Count == 0)
        {
            TempData["Error"] = "Please choose at least one photo.";
            return RedirectToAction(nameof(Upload), new { area = "Admin" });
        }
        if (photos.Count > MaxPerUpload)
        {
            TempData["Error"] = $"Please upload at most {MaxPerUpload} photos at a time.";
            return RedirectToAction(nameof(Upload), new { area = "Admin" });
        }

        var saved = 0;
        var problems = new List<string>();

        foreach (var file in photos)
        {
            var (path, error) = await _images.SaveAsync(file, "gallery");
            if (error != null)
            {
                problems.Add($"{Path.GetFileName(file.FileName)}: {error}");
                continue;
            }

            saved++;
            _db.GalleryImages.Add(new GalleryImage
            {
                Title = MakeTitle(titlePrefix, file.FileName, saved, photos.Count),
                ImagePath = path!
            });
        }

        if (saved > 0)
        {
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{saved} photo(s) uploaded.";
        }
        if (problems.Count > 0)
            TempData["Error"] = "Some photos were not uploaded. " + string.Join(" ", problems);

        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(int id, string title)
    {
        var image = await _db.GalleryImages.FindAsync(id);
        if (image == null)
            return NotFound();

        title = title?.Trim() ?? string.Empty;
        if (title.Length == 0 || title.Length > 150)
        {
            TempData["Error"] = "The title must be between 1 and 150 characters.";
            return RedirectToAction(nameof(Index), new { area = "Admin" });
        }

        image.Title = title;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Photo title updated.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var image = await _db.GalleryImages.FindAsync(id);
        if (image == null)
            return NotFound();

        var path = image.ImagePath;
        _db.GalleryImages.Remove(image);
        await _db.SaveChangesAsync();
        _images.Delete(path);

        TempData["Success"] = "The photo was deleted.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // Uses the typed title (numbered when there are several photos), or the file name as a fallback
    private static string MakeTitle(string? prefix, string fileName, int number, int total)
    {
        string title;
        if (!string.IsNullOrWhiteSpace(prefix))
            title = total > 1 ? $"{prefix.Trim()} {number}" : prefix.Trim();
        else
            title = Path.GetFileNameWithoutExtension(fileName).Replace('-', ' ').Replace('_', ' ').Trim();

        if (title.Length == 0)
            title = "WelfareProgram photo";

        return title.Length > 150 ? title[..150] : title;
    }
}