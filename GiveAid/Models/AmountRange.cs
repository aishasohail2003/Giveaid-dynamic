using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// An option in the "by amount" dropdown, for example "Rs. 501-1500"
public class AmountRange
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Label { get; set; } = string.Empty;

    public decimal MinAmount { get; set; }

    // Null means no upper limit (for example "Rs. 10001 and above")
    public decimal? MaxAmount { get; set; }

    public int SortOrder { get; set; }
}