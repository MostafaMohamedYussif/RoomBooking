using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Abstractions;

public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int roomId, CancellationToken cancellationToken);
}
