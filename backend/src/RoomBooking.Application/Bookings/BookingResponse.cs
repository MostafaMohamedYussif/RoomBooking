using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Bookings;

public sealed record BookingResponse(
    int Id,
    int RoomId,
    string Title,
    string BookedBy,
    DateTime StartTime,
    DateTime EndTime,
    DateTime CreatedAt)
{
    public static BookingResponse FromEntity(Booking booking) =>
        new(booking.Id,
            booking.RoomId,
            booking.Title,
            booking.BookedBy,
            booking.StartTime,
            booking.EndTime,
            booking.CreatedAt);
}
