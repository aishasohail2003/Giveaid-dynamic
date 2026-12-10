using GiveAid.Web.Services;

namespace GiveAid.Web.ViewModels;

public class AdminFraudDetectionViewModel
{
    public List<FraudAlert> Alerts { get; set; } = new();
    public int HighCount => Alerts.Count(a => a.RiskLevel == "High");
    public int MediumCount => Alerts.Count(a => a.RiskLevel == "Medium");
    public int LowCount => Alerts.Count(a => a.RiskLevel == "Low");
    public int ScannedCount { get; set; }
}
