using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// An NGO associated with Give-AID. Admin can add new ones.
public class Ngo
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    [EmailAddress, StringLength(150)]
    public string? ContactEmail { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(250)]
    public string? Website { get; set; }

    public DateTime AddedOn { get; set; } = DateTime.Now;
}