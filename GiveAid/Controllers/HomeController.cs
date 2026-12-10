using GiveAid.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace GiveAid.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // The public site lives in the User area; never show the scaffold page.
            return RedirectToAction("Index", "Home", new { area = "User" });
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
