using System.Security.Claims;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
public class ProgramsController : Controller
{
    private readonly AppDbContext _db;

    public ProgramsController(AppDbContext db)
    {
        _db = db;
    }

    // List of programs, optionally filtered by category and city
    public async Task<IActionResult> Index(string? category, string? city)
    {
        var query = _db.Programs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);
        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(p => p.Location == city);

        ViewBag.Categories = await _db.Programs
            .Select(p => p.Category).Distinct().OrderBy(c => c).ToListAsync();
        var cities = await _db.Programs
            .Where(p => p.Location != null && p.Location != "")
            .Select(p => p.Location!)
            .Distinct().OrderBy(c => c).ToListAsync();
        if (!string.IsNullOrWhiteSpace(city) && !cities.Contains(city, StringComparer.OrdinalIgnoreCase))
            cities.Add(city);
        ViewBag.Cities = cities;
        ViewBag.SelectedCategory = category;
        ViewBag.SelectedCity = city;

        var programs = await query.OrderByDescending(p => p.EventDate).ToListAsync();
        return View(programs);
    }

    // "I want to take part" form (login required)
    [HttpGet]
    [Authorize(AuthenticationSchemes = "UserScheme")]
    public async Task<IActionResult> Interest(int id)
    {
        var program = await _db.Programs.FindAsync(id);
        if (program == null || !program.IsUpcoming)
            return NotFound();

        return View(new ProgramInterestViewModel { ProgramId = id, Program = program });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(AuthenticationSchemes = "UserScheme")]
    public async Task<IActionResult> Interest(ProgramInterestViewModel model)
    {
        var program = await _db.Programs.FindAsync(model.ProgramId);
        if (program == null || !program.IsUpcoming)
            return NotFound();

        model.Program = program;
        if (!ModelState.IsValid)
            return View(model);

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var memberId))
            return Challenge("UserScheme");

        // One interest per member per program
        var alreadySent = await _db.ProgramInterests
            .AnyAsync(i => i.MemberId == memberId && i.ProgramId == program.Id);
        if (alreadySent)
        {
            TempData["Error"] = "You have already shown interest in this program.";
            return RedirectToAction(nameof(Index), new { area = "User" });
        }

        _db.ProgramInterests.Add(new ProgramInterest
        {
            MemberId = memberId,
            ProgramId = program.Id,
            Message = model.Message?.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Thank you! Your interest in \"{program.Title}\" has been recorded.";
        return RedirectToAction(nameof(Index), new { area = "User" });
    }
}