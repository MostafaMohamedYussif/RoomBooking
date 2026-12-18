using RoomBooking.Application.Abstractions;

namespace RoomBooking.Application.Rooms;

public sealed class RoomService(IRoomRepository rooms) : IRoomService
{
    public async Task<IReadOnlyList<RoomResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var allRooms = await rooms.GetAllAsync(cancellationToken);
        return allRooms.Select(RoomResponse.FromEntity).ToList();
    }
}
