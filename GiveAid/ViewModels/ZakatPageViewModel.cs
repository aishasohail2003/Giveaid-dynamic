using GiveAid.Web.Models;

namespace GiveAid.Web.ViewModels;

// The Zakat page shows the calculator plus an inline Sadaqah payment form.
public class ZakatPageViewModel
{
    // Active causes shown in the cause dropdowns
    public List<Cause> Causes { get; set; } = new();

    // Card details posted by the "Give Sadaqah" form
    public DonateViewModel Sadaqah { get; set; } = new();
}
