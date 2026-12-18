using System.Globalization;

namespace RoomBooking.Tests;

/// <summary>Short, readable times for test cases, all on a fixed Monday.</summary>
internal static class TestTime
{
    public static readonly DateOnly Day = new(2030, 1, 7);

    /// <summary>"09:30" -> 2030-01-07 09:30.</summary>
    public static DateTime At(string time) =>
        Day.ToDateTime(TimeOnly.Parse(time, CultureInfo.InvariantCulture));

    /// <summary>"2030-01-08 09:00" -> that exact date and time.</summary>
    public static DateTime On(string dateTime) =>
        DateTime.Parse(dateTime, CultureInfo.InvariantCulture);
}
