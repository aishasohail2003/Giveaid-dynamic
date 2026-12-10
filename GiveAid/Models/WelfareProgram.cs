using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A welfare program or event conducted by the NGOs
public class WelfareProgram
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    // Education / Health Care / Specially Challenged Children
    [Required, StringLength(60)]
    public string Category { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(150)]
    public string? Location { get; set; }

    public DateTime EventDate { get; set; } = DateTime.Today;

    [StringLength(250)]
    public string? ImagePath { get; set; }

    // Upcoming programs are the ones users can show interest in
    public bool IsUpcoming => EventDate.Date >= DateTime.Today;
}