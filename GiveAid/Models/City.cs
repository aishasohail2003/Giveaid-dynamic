using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A city that can be selected in dropdowns (programs, NGOs, registration).
// Admins can add new cities so they appear everywhere.
public class City
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;
}
