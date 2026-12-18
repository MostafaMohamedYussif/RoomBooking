using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Tests.Application;

internal sealed class FakeRoomRepository(params int[] roomIds) : IRoomRepository
{
    public Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Room>>(
            roomIds.Select(id => new Room { Id = id, Name = $"Room {id}", Capacity = 6, Floor = 1 }).ToList());

    public Task<bool> ExistsAsync(int roomId, CancellationToken cancellationToken) =>
        Task.FromResult(roomIds.Contains(roomId));
}

internal sealed class InMemoryBookingRepository : IBookingRepository
{
    private int _nextId = 1;

    public List<Booking> Bookings { get; } = [];

    public Task<IReadOnlyList<Booking>> GetForRoomOnDateAsync(
        int roomId, DateOnly date, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Booking>>(Bookings
            .Where(b => b.RoomId == roomId && DateOnly.FromDateTime(b.StartTime) == date)
            .OrderBy(b => b.StartTime)
            .ToList());

    public Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken) =>
        Task.FromResult(Bookings.FirstOrDefault(b => b.Id == bookingId));

    public void Add(Booking booking)
    {
        booking.Id = _nextId++;
        Bookings.Add(booking);
    }

    public void Remove(Booking booking) => Bookings.Remove(booking);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }

    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken) =>
        operation();
}
