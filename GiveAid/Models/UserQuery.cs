using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A question raised by a user from the Help Centre; the admin replies to it
public class UserQuery
{
    public int Id { get; set; }

    public int MemberId { get; set; }
    public Member? Member { get; set; }

    [Required, StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedOn { get; set; } = DateTime.Now;

    // Filled in when the admin replies
    [StringLength(2000)]
    public string? Reply { get; set; }
    public DateTime? RepliedOn { get; set; }
}