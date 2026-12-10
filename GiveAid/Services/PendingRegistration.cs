using System.Security.Cryptography;
using System.Text;

namespace GiveAid.Web.Services;

// A registration waiting for its email to be verified.
// Nothing is written to the Members table until the code is confirmed.
public class PendingRegistration
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? Occupation { get; set; }
    public string? Organization { get; set; }

    // The code itself is never stored, only a salted hash of it
    public string CodeSalt { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresUtc { get; set; }
    public DateTime LastSentUtc { get; set; }
    public int Attempts { get; set; }
    public int ResendCount { get; set; }

    // Where to send the user after successful verification (e.g. donate page)
    public string? ReturnUrl { get; set; }
}

public static class VerificationCodes
{
    public static string NewCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public static string NewSalt() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    public static string Hash(string code, string salt) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + ":" + code)));

    public static bool Matches(string code, string salt, string expectedHash) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Hash(code, salt)),
            Encoding.UTF8.GetBytes(expectedHash));

    // "john.smith@gmail.com" -> "jo*******@gmail.com"
    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0) return email;
        var local = email[..at];
        var shown = Math.Min(2, local.Length);
        return local[..shown] + new string('*', Math.Max(local.Length - shown, 3)) + email[at..];
    }
}