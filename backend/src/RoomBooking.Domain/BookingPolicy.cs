namespace RoomBooking.Domain;

/// <summary>
/// The booking rules that only depend on the requested times (no database needed).
/// The overlap rule lives on <see cref="Entities.Booking.OverlapsWith"/>.
/// </summary>
public static class BookingPolicy
{
    public static readonly TimeSpan WorkdayStart = new(8, 0, 0);
    public static readonly TimeSpan WorkdayEnd = new(20, 0, 0);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    public const int TitleMaxLength = 100;
    public const int BookedByMaxLength = 100;

    /// <summary>
    /// Checks the time rules in a fixed order and returns the first one that is broken,
    /// or <c>null</c> when the requested slot is valid.
    /// </summary>
    public static string? GetTimeRuleViolation(DateTime start, DateTime end, DateTime now)
    {
        if (end <= start)
            return "End time must be after start time.";

        if (start < now)
            return "A booking can't be made in the past.";

        if (start.Date != end.Date)
            return "A booking must start and end on the same day.";

        if (start.TimeOfDay < WorkdayStart || end.TimeOfDay > WorkdayEnd)
            return $"Bookings must be within working hours ({WorkdayStart:hh\\:mm} to {WorkdayEnd:hh\\:mm}).";

        if (end - start > MaxDuration)
            return $"A booking can't be longer than {MaxDuration.TotalHours} hours.";

        return null;
    }
}
