using RoomBooking.Application.Abstractions;
using RoomBooking.Application.Common.Exceptions;
using RoomBooking.Domain;
using RoomBooking.Domain.Entities;

namespace RoomBooking.Application.Bookings;

public sealed class BookingService(
    IRoomRepository rooms,
    IBookingRepository bookings,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IBookingService
{
    public async Task<IReadOnlyList<BookingResponse>> GetForRoomOnDateAsync(
        int roomId, DateOnly date, CancellationToken cancellationToken)
    {
        await EnsureRoomExistsAsync(roomId, cancellationToken);

        var roomBookings = await bookings.GetForRoomOnDateAsync(roomId, date, cancellationToken);
        return roomBookings.Select(BookingResponse.FromEntity).ToList();
    }

    public async Task<BookingResponse> GetByIdAsync(int bookingId, CancellationToken cancellationToken)
    {
        var booking = await bookings.GetByIdAsync(bookingId, cancellationToken)
            ?? throw new NotFoundException($"Booking {bookingId} was not found.");

        return BookingResponse.FromEntity(booking);
    }

    public async Task<CreatedBookingResponse> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var roomId = request.RoomId!.Value;
        var start = ToOfficeTime(request.StartTime!.Value);
        var end = ToOfficeTime(request.EndTime!.Value);
        var now = timeProvider.GetLocalNow().DateTime;

        // 1. Time rules (cheap, no database) -> 400
        var violation = BookingPolicy.GetTimeRuleViolation(start, end, now);
        if (violation is not null)
            throw new BusinessRuleException(violation);

        // 2. The room must exist -> 404
        await EnsureRoomExistsAsync(roomId, cancellationToken);

        // 3. Overlap check and insert in one transaction, so two concurrent
        //    requests can't both pass the check and book the same slot -> 409
        return await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Bookings never span midnight, so only bookings on the same day can clash.
            var sameDayBookings = await bookings.GetForRoomOnDateAsync(
                roomId, DateOnly.FromDateTime(start), cancellationToken);

            var clash = sameDayBookings.FirstOrDefault(b => b.OverlapsWith(start, end));
            if (clash is not null)
                throw new ConflictException(
                    $"The room is already booked from {clash.StartTime:HH:mm} to {clash.EndTime:HH:mm} (\"{clash.Title}\"). " +
                    $"Choose a time that ends by {clash.StartTime:HH:mm} or starts at {clash.EndTime:HH:mm} or later.");

            var cancelToken = CancelToken.Generate();
            var booking = new Booking
            {
                RoomId = roomId,
                Title = request.Title!.Trim(),
                BookedBy = request.BookedBy!.Trim(),
                StartTime = start,
                EndTime = end,
                CreatedAt = now,
                CancelTokenHash = CancelToken.Hash(cancelToken)
            };

            bookings.Add(booking);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return CreatedBookingResponse.FromEntity(booking, cancelToken);
        }, cancellationToken);
    }

    public async Task CancelAsync(int bookingId, string? cancelToken, CancellationToken cancellationToken)
    {
        var booking = await bookings.GetByIdAsync(bookingId, cancellationToken)
            ?? throw new NotFoundException(
                $"Booking {bookingId} was not found. It may already have been cancelled; refresh the schedule.");

        if (string.IsNullOrWhiteSpace(cancelToken))
            throw new ForbiddenException(
                "Only the person who made this booking can cancel it. " +
                $"Send the cancelToken you received when booking in the {CancelToken.HeaderName} header.");

        if (!CancelToken.Matches(cancelToken.Trim(), booking.CancelTokenHash))
            throw new ForbiddenException(
                "The cancel token does not match this booking. Only the person who made the booking can cancel it.");

        bookings.Remove(booking);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureRoomExistsAsync(int roomId, CancellationToken cancellationToken)
    {
        if (!await rooms.ExistsAsync(roomId, cancellationToken))
            throw new NotFoundException(
                $"Room {roomId} was not found. Use GET /api/rooms to see the available rooms.");
    }

    /// <summary>
    /// All times are stored as office local time. Times sent without an offset are taken as-is;
    /// times sent in UTC (ending in "Z") are converted to office time first.
    /// </summary>
    private DateTime ToOfficeTime(DateTime value)
    {
        var officeTime = value.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(value, timeProvider.LocalTimeZone)
            : value;

        return DateTime.SpecifyKind(officeTime, DateTimeKind.Unspecified);
    }
}
