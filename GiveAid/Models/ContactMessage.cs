using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A message sent from the public Contact page
public class ContactMessage
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    public DateTime SentOn { get; set; } = DateTime.Now;
    public bool IsRead { get; set; }
}