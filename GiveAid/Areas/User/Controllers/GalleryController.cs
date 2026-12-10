using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.User.Controllers;

[Area("User")]
public class GalleryController : Controller
{
    private readonly AppDbContext _db;

    public GalleryController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var images = await _db.GalleryImages
            .OrderByDescending(g => g.UploadedOn)
            .ToListAsync();

        return View(images);
    }
}