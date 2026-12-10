using System.Security.Cryptography;

namespace GiveAid.Web.Services;

// Generates unique, non-guessable donor codes for personal quick-donate QR links (/d/{code})
public static class DonorCodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string NewCode(int randomLength = 10)
    {
        Span<char> chars = stackalloc char[3 + randomLength];
        chars[0] = 'G';
        chars[1] = 'A';
        chars[2] = '-';

        for (int i = 0; i < randomLength; i++)
        {
            chars[3 + i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return new string(chars);
    }
}
