namespace GiveAid.Web.ViewModels;

public class MyQrCodeViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string DonorCode { get; set; } = string.Empty;
    public string QuickDonateUrl { get; set; } = string.Empty;
    public string QrCodeSvg { get; set; } = string.Empty;

    public bool HasSavedCard { get; set; }
    public string? SavedCardType { get; set; }
    public string? SavedCardLast4 { get; set; }
}