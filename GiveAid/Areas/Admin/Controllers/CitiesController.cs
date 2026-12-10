using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class CitiesController : AdminBaseController
{
    private readonly AppDbContext _db;

    public CitiesController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var cities = await _db.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CityRowViewModel { Id = c.Id, Name = c.Name })
            .ToListAsync();

        return View(new CityListViewModel { Cities = cities });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        var value = name?.Trim() ?? string.Empty;

        if (value.Length == 0 || value.Length > 80)
        {
            TempData["Error"] = "Enter a city name (up to 80 characters).";
            return RedirectToAction(nameof(Index));
        }

        var exists = await _db.Cities.AnyAsync(c => c.Name.ToLower() == value.ToLower());
        if (exists)
        {
            TempData["Error"] = $"\"{value}\" is already in the city list.";
            return RedirectToAction(nameof(Index));
        }

        _db.Cities.Add(new City { Name = value });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"City \"{value}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var city = await _db.Cities.FindAsync(id);
        if (city == null)
            return NotFound();

        _db.Cities.Remove(city);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"City \"{city.Name}\" was removed.";
        return RedirectToAction(nameof(Index));
    }
}
