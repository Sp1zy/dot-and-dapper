using DotDapper.Api.Domain;
using DotDapper.Api.Staff;
using static DotDapper.Api.Domain.BookingStatus;

namespace DotDapper.Api.Tests.Staff;

public sealed class BookingStatusRulesTests
{
    private static readonly DateTime Start = new(2026, 12, 8, 13, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Before = Start.AddMinutes(-1);
    private static readonly DateTime After = Start.AddMinutes(1);

    [Theory]
    [InlineData(Confirmed, Completed)]
    [InlineData(Confirmed, NoShow)]
    [InlineData(Completed, NoShow)]  // fix a mistake
    [InlineData(NoShow, Completed)]
    [InlineData(Completed, Confirmed)] // undo
    [InlineData(NoShow, Confirmed)]
    public void Allowed_once_the_appointment_has_started(BookingStatus from, BookingStatus to) =>
        Assert.Equal(StatusChangeCheck.Allowed, BookingStatusRules.CanChange(from, to, Start, After));

    [Fact]
    public void Exactly_at_the_start_time_counts_as_started() =>
        Assert.Equal(StatusChangeCheck.Allowed, BookingStatusRules.CanChange(Confirmed, Completed, Start, Start));

    [Theory]
    [InlineData(Completed)]
    [InlineData(NoShow)]
    public void Finishing_before_the_start_is_refused(BookingStatus to) =>
        Assert.Equal(StatusChangeCheck.NotStartedYet, BookingStatusRules.CanChange(Confirmed, to, Start, Before));

    [Fact]
    public void Undo_to_confirmed_works_any_time() =>
        Assert.Equal(StatusChangeCheck.Allowed, BookingStatusRules.CanChange(NoShow, Confirmed, Start, Before));

    [Theory]
    [InlineData(Completed)]
    [InlineData(NoShow)]
    [InlineData(Confirmed)]
    public void Cancelled_bookings_are_final(BookingStatus to) =>
        Assert.Equal(StatusChangeCheck.BookingCancelled, BookingStatusRules.CanChange(Cancelled, to, Start, After));

    [Theory]
    [InlineData(Confirmed)]
    [InlineData(Completed)]
    [InlineData(Cancelled)]
    public void Cancelling_goes_through_the_cancel_endpoint(BookingStatus from) =>
        Assert.Equal(StatusChangeCheck.UseCancel, BookingStatusRules.CanChange(from, Cancelled, Start, After));

    [Fact]
    public void Same_status_is_a_no_op() =>
        Assert.Equal(StatusChangeCheck.Unchanged, BookingStatusRules.CanChange(Completed, Completed, Start, After));

    [Theory]
    [InlineData(Confirmed, true)]
    [InlineData(Cancelled, true)] // idempotent
    [InlineData(Completed, false)]
    [InlineData(NoShow, false)]
    public void Staff_can_cancel_unless_the_booking_is_finished(BookingStatus status, bool expected) =>
        Assert.Equal(expected, BookingStatusRules.CanStaffCancel(status));
}
