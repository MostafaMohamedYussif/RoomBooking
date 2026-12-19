namespace RoomBooking.Application.Bookings;

public interface IBookingService
{
    Task<IReadOnlyList<BookingResponse>> GetForRoomOnDateAsync(int roomId, DateOnly date, CancellationToken cancellationToken);

    Task<BookingResponse> GetByIdAsync(int bookingId, CancellationToken cancellationToken);

    Task<CreatedBookingResponse> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken);

    Task CancelAsync(int bookingId, string? cancelToken, CancellationToken cancellationToken);
}
