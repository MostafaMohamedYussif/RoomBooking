namespace RoomBooking.Domain;

/// <summary>
/// The business constants behind the booking rules, kept in one place.
/// </summary>
public static class BookingPolicy
{
    public static readonly TimeSpan WorkdayStart = new(8, 0, 0);
    public static readonly TimeSpan WorkdayEnd = new(20, 0, 0);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    public const int TitleMaxLength = 100;
    public const int BookedByMaxLength = 100;
}
