namespace RoomBooking.Domain.Entities;

public class Booking
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string BookedBy { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>SHA-256 hash of the secret token needed to cancel this booking.</summary>
    public string CancelTokenHash { get; set; } = string.Empty;

    /// <summary>
    /// Bookings are treated as half-open intervals [StartTime, EndTime),
    /// so a booking ending at 10:00 does not overlap one starting at 10:00.
    /// </summary>
    public bool OverlapsWith(DateTime start, DateTime end) =>
        start < EndTime && end > StartTime;
}
