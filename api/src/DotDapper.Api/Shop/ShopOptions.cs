namespace DotDapper.Api.Shop;

public sealed class ShopOptions
{
    public const string Section = "Shop";

    public string Name { get; set; } = "Dot & Dapper";
    public string TimeZone { get; set; } = "Europe/Stockholm";

    /// <summary>Booking grid size. Bookings occupy whole slots.</summary>
    public int SlotMinutes { get; set; } = 15;

    /// <summary>Earliest bookable time is now + this.</summary>
    public int MinLeadMinutes { get; set; } = 120;

    /// <summary>How far ahead customers can book.</summary>
    public int MaxDaysAhead { get; set; } = 30;

    /// <summary>Customers can cancel online up to this many hours before the appointment.</summary>
    public int CancellationCutoffHours { get; set; } = 24;

    /// <summary>Shop opening hours for display. Key = day name, value = "09:00-19:00" or empty when closed.</summary>
    public Dictionary<string, string> OpeningHours { get; set; } = new()
    {
        ["Monday"] = "09:00-19:00",
        ["Tuesday"] = "09:00-19:00",
        ["Wednesday"] = "09:00-19:00",
        ["Thursday"] = "09:00-19:00",
        ["Friday"] = "09:00-19:00",
        ["Saturday"] = "10:00-16:00",
        ["Sunday"] = "",
    };
}
