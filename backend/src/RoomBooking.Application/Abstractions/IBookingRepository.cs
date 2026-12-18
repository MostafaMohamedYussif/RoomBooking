using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Abstractions;

public interface IBookingRepository
{
    /// <summary>
    /// Returns the bookings of a room that start on the given date, ordered by start time.
    /// </summary>
    Task<IReadOnlyList<Booking>> GetForRoomOnDateAsync(int roomId, DateOnly date, CancellationToken cancellationToken);

    Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken);

    void Add(Booking booking);

    void Remove(Booking booking);
}
