using DotDapper.Api.Domain;

namespace DotDapper.Api.Staff;

public enum StatusChangeCheck
{
    Allowed,
    /// <summary>Same status as now; nothing to do.</summary>
    Unchanged,
    /// <summary>Cancelled bookings are final (their time may already be booked by someone else).</summary>
    BookingCancelled,
    /// <summary>Completed / no-show can only be set once the appointment has started.</summary>
    NotStartedYet,
    /// <summary>Cancelling goes through the cancel endpoint, which also frees the time.</summary>
    UseCancel,
}

/// <summary>
/// Which status changes staff may make. Pure (no database, no clock) so every rule has a fast unit test.
/// Confirmed → completed / no-show after the start time; completed ↔ no-show and back to confirmed to fix mistakes.
/// </summary>
public static class BookingStatusRules
{
    public static StatusChangeCheck CanChange(BookingStatus from, BookingStatus to, DateTime startUtc, DateTime nowUtc)
    {
        if (to == BookingStatus.Cancelled) return StatusChangeCheck.UseCancel;
        if (from == BookingStatus.Cancelled) return StatusChangeCheck.BookingCancelled;
        if (from == to) return StatusChangeCheck.Unchanged;
        if (to is BookingStatus.Completed or BookingStatus.NoShow && nowUtc < startUtc) return StatusChangeCheck.NotStartedYet;
        return StatusChangeCheck.Allowed;
    }

    /// <summary>Staff can cancel any confirmed booking, with no cutoff. Finished ones (completed / no-show) are history.</summary>
    public static bool CanStaffCancel(BookingStatus status) => status is BookingStatus.Confirmed or BookingStatus.Cancelled;
}
