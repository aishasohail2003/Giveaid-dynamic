using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Web.Areas.Admin.Controllers;

public class FraudDetectionController : AdminBaseController
{
    private readonly FraudDetectionService _fraud;

    public FraudDetectionController(FraudDetectionService fraud)
    {
        _fraud = fraud;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _fraud.AnalyzeRecentDonationsAsync(250);
        var vm = new AdminFraudDetectionViewModel
        {
            Alerts = result.Alerts,
            ScannedCount = result.ScannedCount
        };
        return View(vm);
    }
}
