using GiveAid.Web.Data;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class AboutPagesController : AdminBaseController
{
    private readonly AppDbContext _db;

    public AboutPagesController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _db.AboutPages.OrderBy(a => a.SortOrder).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var page = await _db.AboutPages.FindAsync(id);
        if (page == null)
            return NotFound();

        return View(new AboutPageEditViewModel
        {
            Id = page.Id,
            Slug = page.Slug,
            Title = page.Title,
            Content = page.Content
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AboutPageEditViewModel model)
    {
        var page = await _db.AboutPages.FindAsync(model.Id);
        if (page == null)
            return NotFound();

        model.Slug = page.Slug;   // never taken from the form

        // Public visitors see this content as raw HTML, so script tags are refused
        if (model.Content?.Contains("<script", StringComparison.OrdinalIgnoreCase) == true)
            ModelState.AddModelError(nameof(model.Content), "Script tags are not allowed in page content");

        if (!ModelState.IsValid)
            return View(model);

        page.Title = model.Title.Trim();
        page.Content = model.Content!;
        page.UpdatedOn = DateTime.Now;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{page.Title}\" was updated.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }
}