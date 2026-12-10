using GiveAid.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class DonationAnalyzerController : AdminBaseController
{
    private readonly DonationAnalyzerService _analyzer;

    public DonationAnalyzerController(DonationAnalyzerService analyzer)
    {
        _analyzer = analyzer;
    }

    public async Task<IActionResult> Index()
    {
        var analysis = await _analyzer.AnalyzeAllAsync();
        return View(analysis);
    }
}
