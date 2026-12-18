using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;
using RoomBooking.Domain.Entities;
using RoomBooking.Infrastructure.Persistence;

namespace RoomBooking.Infrastructure.Repositories;

public class RoomRepository(AppDbContext dbContext) : IRoomRepository
{
    public async Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(int roomId, CancellationToken cancellationToken) =>
        dbContext.Rooms.AnyAsync(r => r.Id == roomId, cancellationToken);
}
