using DotDapper.Api.Domain;

namespace DotDapper.Api.Bookings;

/// <summary>How booking statuses are spelled in the API: "confirmed", "cancelled", "completed", "no-show".</summary>
public static class BookingStatusNames
{
    public static string ToApi(BookingStatus status) => status switch
    {
        BookingStatus.Confirmed => "confirmed",
        BookingStatus.Cancelled => "cancelled",
        BookingStatus.Completed => "completed",
        BookingStatus.NoShow => "no-show",
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };

    public static bool TryParse(string? value, out BookingStatus status)
    {
        status = default;
        switch (value?.Trim().ToLowerInvariant())
        {
            case "confirmed": status = BookingStatus.Confirmed; return true;
            case "cancelled": status = BookingStatus.Cancelled; return true;
            case "completed": status = BookingStatus.Completed; return true;
            case "no-show": status = BookingStatus.NoShow; return true;
            default: return false;
        }
    }
}
