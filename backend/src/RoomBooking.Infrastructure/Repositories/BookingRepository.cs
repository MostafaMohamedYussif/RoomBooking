using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Entities;
using RoomBooking.Infrastructure.Persistence;

namespace RoomBooking.Infrastructure.Repositories;

public class BookingRepository(AppDbContext dbContext) : IBookingRepository
{
    public async Task<IReadOnlyList<Booking>> GetForRoomOnDateAsync(
        int roomId, DateOnly date, CancellationToken cancellationToken)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var nextDayStart = dayStart.AddDays(1);

        return await dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.RoomId == roomId && b.StartTime >= dayStart && b.StartTime < nextDayStart)
            .OrderBy(b => b.StartTime)
            .ToListAsync(cancellationToken);
    }

    public Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken) =>
        dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);

    public void Add(Booking booking) => dbContext.Bookings.Add(booking);

    public void Remove(Booking booking) => dbContext.Bookings.Remove(booking);
}
