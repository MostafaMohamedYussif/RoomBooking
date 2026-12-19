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

    private const string DateTimeFormat = "yyyy-MM-dd HH:mm";
    private const string TimeFormat = "HH:mm";
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// Checks the time rules in a fixed order and returns the first one that is broken,
    /// or <c>null</c> when the requested slot is valid. Each message says what was sent,
    /// what is wrong with it and what to do instead, so the frontend can show it as-is.
    /// </summary>
    public static string? GetTimeRuleViolation(DateTime start, DateTime end, DateTime now)
    {
        if (end <= start)
        {
            // Show dates too when the two times fall on different days, otherwise "10:00 before 09:00" is confusing.
            var format = start.Date == end.Date ? TimeFormat : DateTimeFormat;
            return $"The end time ({end.ToString(format)}) must be after the start time ({start.ToString(format)}). " +
                   "Choose a later end time.";
        }

        if (start < now)
            return $"The start time {start.ToString(DateTimeFormat)} is in the past (it is now {now.ToString(DateTimeFormat)}). " +
                   "Choose a start time in the future.";

        if (start.Date != end.Date)
            return $"The booking starts on {start.ToString(DateFormat)} but ends on {end.ToString(DateFormat)}. " +
                   $"A booking must start and end on the same day; choose an end time on {start.ToString(DateFormat)}.";

        if (start.TimeOfDay < WorkdayStart)
            return $"The booking starts at {start.ToString(TimeFormat)}, before working hours. " +
                   $"Bookings must be between {WorkingHours}; choose a start time of {WorkdayStart:hh\\:mm} or later.";

        if (end.TimeOfDay > WorkdayEnd)
            return $"The booking ends at {end.ToString(TimeFormat)}, after working hours. " +
                   $"Bookings must be between {WorkingHours}; choose an end time of {WorkdayEnd:hh\\:mm} or earlier.";

        if (end - start > MaxDuration)
            return $"The booking is {FormatDuration(end - start)} long, but the maximum is {FormatDuration(MaxDuration)}. " +
                   $"Choose an end time no later than {(start + MaxDuration).ToString(TimeFormat)}.";

        return null;
    }

    private static string WorkingHours => $"{WorkdayStart:hh\\:mm} and {WorkdayEnd:hh\\:mm}";

    /// <summary>4h -> "4 hours", 5h30m -> "5 hours 30 minutes", 1h1m -> "1 hour 1 minute".</summary>
    private static string FormatDuration(TimeSpan duration)
    {
        var hours = (int)duration.TotalHours;
        var minutes = duration.Minutes;

        var parts = new List<string>();
        if (hours > 0) parts.Add(hours == 1 ? "1 hour" : $"{hours} hours");
        if (minutes > 0) parts.Add(minutes == 1 ? "1 minute" : $"{minutes} minutes");
        return string.Join(" ", parts);
    }
}
