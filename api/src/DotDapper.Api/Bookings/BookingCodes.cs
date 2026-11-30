using System.Security.Cryptography;
using System.Text;

namespace DotDapper.Api.Bookings;

public static class BookingCodes
{
    // No 0/O, 1/I/L — easy to read out over the phone.
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    /// <summary>Short public code like "DD-7K3QX" shown on the ticket.</summary>
    public static string NewPublicCode() =>
        "DD-" + string.Create(5, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++) span[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });

    /// <summary>Secret token for the private manage/cancel link (256 bits, URL-safe).</summary>
    public static string NewManageToken() => Base64Url(RandomNumberGenerator.GetBytes(32));

    /// <summary>Only the hash is stored, so a database leak doesn't expose working cancel links.</summary>
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static bool Verify(string? token, string storedHash)
    {
        if (string.IsNullOrEmpty(token)) return false;
        var actual = Encoding.ASCII.GetBytes(Hash(token));
        var expected = Encoding.ASCII.GetBytes(storedHash);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
