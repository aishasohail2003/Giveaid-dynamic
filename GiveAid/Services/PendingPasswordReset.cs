namespace GiveAid.Web.Services;

// A password reset waiting for its emailed code to be confirmed.
// The code itself is never stored, only a salted hash of it.
public class PendingPasswordReset
{
    public int MemberId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string CodeSalt { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresUtc { get; set; }
    public DateTime LastSentUtc { get; set; }
    public int Attempts { get; set; }
}
