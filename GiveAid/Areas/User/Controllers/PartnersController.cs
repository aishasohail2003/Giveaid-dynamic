using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
public class PartnersController : Controller
{
    private readonly AppDbContext _db;

    public PartnersController(AppDbContext db)
    {
        _db = db;
    }

    // Partner companies with logos, plus the NGOs in the network
    public async Task<IActionResult> Index()
    {
        ViewBag.Ngos = await _db.Ngos.OrderBy(n => n.Name).ToListAsync();

        var partners = await _db.Partners
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(partners);
    }
}