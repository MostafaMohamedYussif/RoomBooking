using RoomBooking.Domain;
using static RoomBooking.Tests.TestTime;

namespace RoomBooking.Tests.Domain;

public class BookingPolicyTests
{
    // "Now" is early in the morning, so every slot on the test day is in the future.
    private static readonly DateTime Now = At("07:00");

    [Theory]
    [InlineData("09:00", "10:00")] // ordinary booking
    [InlineData("08:00", "09:00")] // starts exactly when the office opens
    [InlineData("19:00", "20:00")] // ends exactly when the office closes
    [InlineData("08:00", "12:00")] // exactly the 4 hour maximum
    [InlineData("09:00", "09:15")] // short booking
    public void GetTimeRuleViolation_ValidSlot_ReturnsNull(string start, string end)
    {
        Assert.Null(BookingPolicy.GetTimeRuleViolation(At(start), At(end), Now));
    }

    [Theory]
    [InlineData("11:00", "10:00", "End time must be after start time.")]
    [InlineData("10:00", "10:00", "End time must be after start time.")]
    [InlineData("07:59", "09:00", "Bookings must be within working hours (08:00 to 20:00).")]
    [InlineData("19:00", "20:01", "Bookings must be within working hours (08:00 to 20:00).")]
    [InlineData("09:00", "13:01", "A booking can't be longer than 4 hours.")]
    [InlineData("08:00", "20:00", "A booking can't be longer than 4 hours.")]
    public void GetTimeRuleViolation_BrokenRule_ReturnsMessage(string start, string end, string expected)
    {
        Assert.Equal(expected, BookingPolicy.GetTimeRuleViolation(At(start), At(end), Now));
    }

    [Fact]
    public void GetTimeRuleViolation_SlotInThePast_ReturnsMessage()
    {
        var now = At("12:00");

        var violation = BookingPolicy.GetTimeRuleViolation(At("10:00"), At("11:00"), now);

        Assert.Equal("A booking can't be made in the past.", violation);
    }

    [Fact]
    public void GetTimeRuleViolation_SlotStartedOneMinuteAgo_ReturnsPastMessage()
    {
        var now = At("10:01");

        var violation = BookingPolicy.GetTimeRuleViolation(At("10:00"), At("11:00"), now);

        Assert.Equal("A booking can't be made in the past.", violation);
    }

    [Fact]
    public void GetTimeRuleViolation_SlotSpansTwoDays_ReturnsMessage()
    {
        var violation = BookingPolicy.GetTimeRuleViolation(
            On("2030-01-07 19:00"), On("2030-01-08 09:00"), Now);

        Assert.Equal("A booking must start and end on the same day.", violation);
    }

    [Fact]
    public void GetTimeRuleViolation_SeveralRulesBroken_ReturnsFirstOneInOrder()
    {
        // End before start AND in the past: the end/start rule is checked first.
        var now = At("15:00");

        var violation = BookingPolicy.GetTimeRuleViolation(At("11:00"), At("10:00"), now);

        Assert.Equal("End time must be after start time.", violation);
    }
}
