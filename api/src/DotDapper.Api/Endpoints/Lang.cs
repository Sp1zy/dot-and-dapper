namespace DotDapper.Api.Endpoints;

/// <summary>Picks "sv" or "en": explicit ?lang= wins, then the Accept-Language header, then English.</summary>
public static class Lang
{
    public static string Resolve(string? lang, HttpRequest request)
    {
        if (string.Equals(lang, "sv", StringComparison.OrdinalIgnoreCase)) return "sv";
        if (string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase)) return "en";
        var header = request.Headers.AcceptLanguage.ToString();
        return header.StartsWith("sv", StringComparison.OrdinalIgnoreCase) ? "sv" : "en";
    }

    public static string Pick(string lang, string en, string sv) => lang == "sv" ? sv : en;
}
