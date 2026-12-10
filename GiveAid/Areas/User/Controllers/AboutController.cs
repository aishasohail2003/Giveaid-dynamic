using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

// Shows the About us pages that the admin edits
[Area("User")]
public class AboutController : Controller
{
    private readonly AppDbContext _db;

    public AboutController(AppDbContext db)
    {
        _db = db;
    }

    // /About/Details/our-mission
    public async Task<IActionResult> Details(string id)
    {
        var page = await _db.AboutPages.FirstOrDefaultAsync(a => a.Slug == id);
        if (page == null)
            return NotFound();

        ViewBag.AllPages = await _db.AboutPages.OrderBy(a => a.SortOrder).ToListAsync();
        return View(page);
    }

    // The "About us" menu title goes to the first page
    public async Task<IActionResult> Index()
    {
        var first = await _db.AboutPages.OrderBy(a => a.SortOrder).FirstOrDefaultAsync();
        return first == null
            ? NotFound()
            : RedirectToAction(nameof(Details), new { area = "User", id = first.Slug });
    }
}