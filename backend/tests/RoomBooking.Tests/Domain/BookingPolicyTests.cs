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
    [InlineData("11:00", "10:00", "must be after the start time")]
    [InlineData("10:00", "10:00", "must be after the start time")]
    [InlineData("07:59", "09:00", "before working hours")]
    [InlineData("19:00", "20:01", "after working hours")]
    [InlineData("09:00", "13:01", "the maximum is 4 hours")]
    [InlineData("08:00", "20:00", "the maximum is 4 hours")]
    public void GetTimeRuleViolation_BrokenRule_ReportsThatRule(string start, string end, string expectedPhrase)
    {
        var violation = BookingPolicy.GetTimeRuleViolation(At(start), At(end), Now);

        Assert.NotNull(violation);
        Assert.Contains(expectedPhrase, violation);
    }

    [Fact]
    public void GetTimeRuleViolation_SlotInThePast_SaysWhenItIsNowAndWhatToDo()
    {
        var violation = BookingPolicy.GetTimeRuleViolation(At("10:00"), At("11:00"), now: At("12:00"));

        Assert.Equal(
            "The start time 2030-01-07 10:00 is in the past (it is now 2030-01-07 12:00). Choose a start time in the future.",
            violation);
    }

    [Fact]
    public void GetTimeRuleViolation_SlotStartedOneMinuteAgo_IsInThePast()
    {
        var violation = BookingPolicy.GetTimeRuleViolation(At("10:00"), At("11:00"), now: At("10:01"));

        Assert.Contains("is in the past", violation);
    }

    [Fact]
    public void GetTimeRuleViolation_SlotSpansTwoDays_SuggestsEndingOnTheStartDay()
    {
        var violation = BookingPolicy.GetTimeRuleViolation(
            On("2030-01-07 19:00"), On("2030-01-08 09:00"), Now);

        Assert.Equal(
            "The booking starts on 2030-01-07 but ends on 2030-01-08. " +
            "A booking must start and end on the same day; choose an end time on 2030-01-07.",
            violation);
    }

    [Fact]
    public void GetTimeRuleViolation_TooLong_SaysHowLongAndTheLatestValidEndTime()
    {
        var violation = BookingPolicy.GetTimeRuleViolation(At("11:00"), At("16:30"), Now);

        Assert.Equal(
            "The booking is 5 hours 30 minutes long, but the maximum is 4 hours. Choose an end time no later than 15:00.",
            violation);
    }

    [Fact]
    public void GetTimeRuleViolation_EndBeforeStartOnAnEarlierDay_ShowsDatesToo()
    {
        var violation = BookingPolicy.GetTimeRuleViolation(
            On("2030-01-08 09:00"), On("2030-01-07 10:00"), Now);

        Assert.Equal(
            "The end time (2030-01-07 10:00) must be after the start time (2030-01-08 09:00). Choose a later end time.",
            violation);
    }

    [Fact]
    public void GetTimeRuleViolation_SeveralRulesBroken_ReportsTheFirstOneInOrder()
    {
        // End before start AND in the past: the end/start rule is checked first.
        var violation = BookingPolicy.GetTimeRuleViolation(At("11:00"), At("10:00"), now: At("15:00"));

        Assert.Contains("must be after the start time", violation);
    }
}
