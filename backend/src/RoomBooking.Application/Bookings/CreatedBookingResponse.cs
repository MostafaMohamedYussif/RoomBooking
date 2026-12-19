using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Bookings;

/// <summary>
/// Returned only by POST /api/bookings. Same fields as <see cref="BookingResponse"/> plus the
/// cancel token, which is never returned again: keep it to be able to cancel the booking.
/// </summary>
public sealed record CreatedBookingResponse(
    int Id,
    int RoomId,
    string Title,
    string BookedBy,
    DateTime StartTime,
    DateTime EndTime,
    DateTime CreatedAt,
    string CancelToken)
{
    public static CreatedBookingResponse FromEntity(Booking booking, string cancelToken) =>
        new(booking.Id,
            booking.RoomId,
            booking.Title,
            booking.BookedBy,
            booking.StartTime,
            booking.EndTime,
            booking.CreatedAt,
            cancelToken);
}
