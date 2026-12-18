using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Rooms;

public sealed record RoomResponse(int Id, string Name, int Capacity, int Floor)
{
    public static RoomResponse FromEntity(Room room) =>
        new(room.Id, room.Name, room.Capacity, room.Floor);
}
