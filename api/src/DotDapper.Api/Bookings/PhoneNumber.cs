using System.Text.RegularExpressions;

namespace DotDapper.Api.Bookings;

/// <summary>Normalises phone numbers to E.164. Swedish local numbers ("070-123 45 67") become "+46701234567".</summary>
public static partial class PhoneNumber
{
    [GeneratedRegex(@"^\+[1-9]\d{7,14}$")]
    private static partial Regex E164();

    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(input)) return false;

        var s = new string(input.Where(c => !char.IsWhiteSpace(c) && c is not '-' and not '(' and not ')' and not '.').ToArray());
        if (s.StartsWith("00")) s = "+" + s[2..];
        else if (s.StartsWith('0')) s = "+46" + s[1..];

        if (!E164().IsMatch(s)) return false;
        normalized = s;
        return true;
    }
}
