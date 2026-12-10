using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class NgosController : AdminBaseController
{
    private readonly AppDbContext _db;

    public NgosController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, string? city)
    {
        var query = _db.Ngos.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(n => n.Name.Contains(s) || (n.City != null && n.City.Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            var c = city.Trim();
            query = query.Where(n => n.City == c);
        }

        ViewBag.Search = search;
        ViewBag.SelectedCity = city;
        ViewBag.Cities = await ProgramCityOptionsAsync(city);
        return View(await query.OrderBy(n => n.Name).ToListAsync());
    }

    // ---------- Add ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Cities = await CityOptionsAsync();
        return View("Form", new Ngo());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,Address,City,ContactEmail,Phone,Website")] Ngo ngo)
    {
        await ValidateAsync(ngo);
        if (!ModelState.IsValid)
        {
            ViewBag.Cities = await CityOptionsAsync(ngo.City);
            return View("Form", ngo);
        }

        ngo.Name = ngo.Name.Trim();
        ngo.AddedOn = DateTime.Now;
        _db.Ngos.Add(ngo);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"NGO \"{ngo.Name}\" was added.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Edit ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ngo = await _db.Ngos.FindAsync(id);
        if (ngo == null)
            return NotFound();

        ViewBag.Cities = await CityOptionsAsync(ngo.City);
        return View("Form", ngo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,Description,Address,City,ContactEmail,Phone,Website")] Ngo posted)
    {
        if (id != posted.Id)
            return NotFound();

        var ngo = await _db.Ngos.FindAsync(id);
        if (ngo == null)
            return NotFound();

        await ValidateAsync(posted);
        if (!ModelState.IsValid)
        {
            ViewBag.Cities = await CityOptionsAsync(posted.City);
            return View("Form", posted);
        }

        // Copy only the editable fields onto the saved record
        ngo.Name = posted.Name.Trim();
        ngo.Description = posted.Description;
        ngo.Address = posted.Address;
        ngo.City = posted.City;
        ngo.ContactEmail = posted.ContactEmail;
        ngo.Phone = posted.Phone;
        ngo.Website = posted.Website;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"NGO \"{ngo.Name}\" was updated.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // ---------- Delete ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ngo = await _db.Ngos.FindAsync(id);
        if (ngo == null)
            return NotFound();

        _db.Ngos.Remove(ngo);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"NGO \"{ngo.Name}\" was deleted.";
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }

    // Extra checks shared by Add and Edit
    private async Task ValidateAsync(Ngo ngo)
    {
        var name = ngo.Name?.Trim() ?? string.Empty;
        if (name.Length > 0 && await _db.Ngos.AnyAsync(n => n.Name == name && n.Id != ngo.Id))
            ModelState.AddModelError(nameof(ngo.Name), "An NGO with this name already exists");

        // The website becomes a clickable link on the public page, so only http and https are accepted
        if (!string.IsNullOrWhiteSpace(ngo.Website) &&
            !(Uri.TryCreate(ngo.Website.Trim(), UriKind.Absolute, out var uri) &&
              (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
        {
            ModelState.AddModelError(nameof(ngo.Website), "The address must start with http:// or https://");
        }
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

    // Cities for the NGO list filter (master list, keeps the selected value).
    private async Task<List<SelectListItem>> ProgramCityOptionsAsync(string? selected = null)
    {
        var master = await _db.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();

        return CityOptions.Build(master, new[] { selected })
            .Select(city => new SelectListItem(city, city,
                string.Equals(city, selected, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
}