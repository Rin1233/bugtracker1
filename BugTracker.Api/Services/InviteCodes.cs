using System.Security.Cryptography;

namespace BugTracker.Api.Services;

public static class InviteCodes
{
    // Без похожих символов (0/O, 1/I), чтобы код легко диктовать.
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string New()
    {
        var chars = new char[4];
        for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return "BUG-" + new string(chars);
    }
}
