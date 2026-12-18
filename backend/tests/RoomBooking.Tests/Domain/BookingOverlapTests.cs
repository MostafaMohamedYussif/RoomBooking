using RoomBooking.Domain.Entities;
using static RoomBooking.Tests.TestTime;

namespace RoomBooking.Tests.Domain;

public class BookingOverlapTests
{
    // The existing booking in every case: 09:00 - 10:00.
    private static readonly Booking Existing = new() { StartTime = At("09:00"), EndTime = At("10:00") };

    [Theory]
    [InlineData("09:30", "10:30")] // starts during the existing booking
    [InlineData("08:30", "09:30")] // ends during the existing booking
    [InlineData("09:00", "10:00")] // exactly the same slot
    [InlineData("09:15", "09:45")] // fully inside
    [InlineData("08:00", "11:00")] // fully surrounds
    [InlineData("09:59", "11:00")] // overlaps by one minute
    public void OverlapsWith_ClashingSlot_ReturnsTrue(string start, string end)
    {
        Assert.True(Existing.OverlapsWith(At(start), At(end)));
    }

    [Theory]
    [InlineData("10:00", "11:00")] // back-to-back, right after
    [InlineData("08:00", "09:00")] // back-to-back, right before
    [InlineData("11:00", "12:00")] // later the same day
    [InlineData("08:00", "08:30")] // earlier the same day
    public void OverlapsWith_FreeSlot_ReturnsFalse(string start, string end)
    {
        Assert.False(Existing.OverlapsWith(At(start), At(end)));
    }
}
