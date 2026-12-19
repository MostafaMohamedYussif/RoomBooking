using Microsoft.Extensions.Time.Testing;
using RoomBooking.Application.Bookings;
using RoomBooking.Application.Common.Exceptions;
using RoomBooking.Domain.Entities;
using static RoomBooking.Tests.TestTime;

namespace RoomBooking.Tests.Application;

public class BookingServiceTests
{
    private const int RoomA = 1;
    private const int RoomB = 2;
    private const int UnknownRoom = 99;

    // The clock is frozen at 07:00 on the test day (the fake's local time zone is UTC).
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(At("07:00"), TimeSpan.Zero));
    private readonly InMemoryBookingRepository _bookings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        _service = new BookingService(new FakeRoomRepository(RoomA, RoomB), _bookings, _unitOfWork, _clock);
    }

    private static CreateBookingRequest Request(int roomId, string start, string end, string title = "Planning") => new()
    {
        RoomId = roomId,
        Title = title,
        BookedBy = "mostafa@example.com",
        StartTime = At(start),
        EndTime = At(end)
    };

    private void SeedBooking(int roomId, string start, string end) =>
        _bookings.Add(new Booking
        {
            RoomId = roomId,
            Title = "Existing",
            BookedBy = "someone",
            StartTime = At(start),
            EndTime = At(end)
        });

    [Fact]
    public async Task CreateAsync_ValidRequest_SavesAndReturnsBooking()
    {
        var result = await _service.CreateAsync(Request(RoomA, "09:00", "10:00", title: "  Sprint planning  "), default);

        Assert.Equal(1, result.Id);
        Assert.Equal("Sprint planning", result.Title); // trimmed
        Assert.Equal(At("09:00"), result.StartTime);
        Assert.Equal(At("10:00"), result.EndTime);
        Assert.Equal(At("07:00"), result.CreatedAt); // taken from the clock
        Assert.Single(_bookings.Bookings);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_OverlappingBooking_ThrowsConflictWithTheBusyTime()
    {
        SeedBooking(RoomA, "09:00", "10:00");

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => _service.CreateAsync(Request(RoomA, "09:30", "10:30"), default));

        Assert.Equal(
            "The room is already booked from 09:00 to 10:00. " +
            "Check the room's schedule to see the booked and available times, then choose a free slot.",
            ex.Message);
        Assert.DoesNotContain("Existing", ex.Message); // other people's meeting titles stay private
        Assert.Single(_bookings.Bookings); // nothing was added
    }

    [Fact]
    public async Task CreateAsync_Conflict_MergesBackToBackBookingsIntoOneBusyBlock()
    {
        SeedBooking(RoomA, "09:00", "10:00");
        SeedBooking(RoomA, "10:00", "11:00");

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => _service.CreateAsync(Request(RoomA, "09:00", "10:00"), default));

        // Not "09:00 to 10:00", which would make 10:00 look free when it isn't.
        Assert.StartsWith("The room is already booked from 09:00 to 11:00.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_Conflict_ListsEverySeparateBusyBlockTheRequestHits()
    {
        SeedBooking(RoomA, "09:00", "10:00");
        SeedBooking(RoomA, "11:00", "12:00");
        SeedBooking(RoomA, "15:00", "16:00"); // outside the request: not mentioned

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => _service.CreateAsync(Request(RoomA, "09:30", "11:30"), default));

        Assert.StartsWith("The room is already booked from 09:00 to 10:00 and from 11:00 to 12:00.", ex.Message);
        Assert.DoesNotContain("15:00", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_BackToBackBookings_AreAllowed()
    {
        SeedBooking(RoomA, "09:00", "10:00");

        await _service.CreateAsync(Request(RoomA, "08:00", "09:00"), default);
        await _service.CreateAsync(Request(RoomA, "10:00", "11:00"), default);

        Assert.Equal(3, _bookings.Bookings.Count);
    }

    [Fact]
    public async Task CreateAsync_SameSlotInAnotherRoom_IsAllowed()
    {
        SeedBooking(RoomA, "09:00", "10:00");

        await _service.CreateAsync(Request(RoomB, "09:00", "10:00"), default);

        Assert.Equal(2, _bookings.Bookings.Count);
    }

    [Fact]
    public async Task CreateAsync_UnknownRoom_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.CreateAsync(Request(UnknownRoom, "09:00", "10:00"), default));
    }

    [Fact]
    public async Task CreateAsync_BrokenTimeRule_ThrowsBusinessRuleWithoutSaving()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(RoomA, "09:00", "14:00"), default));

        Assert.Contains("the maximum is 4 hours", ex.Message);
        Assert.Empty(_bookings.Bookings);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_TimeRulesAreCheckedBeforeTheRoomExists()
    {
        // Invalid times for a room that doesn't exist: the cheaper time check answers first.
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(UnknownRoom, "11:00", "10:00"), default));
    }

    [Fact]
    public async Task CreateAsync_SlotThatHasStarted_IsRejectedOnceTheClockMovesOn()
    {
        var request = Request(RoomA, "09:00", "10:00");

        _clock.Advance(TimeSpan.FromHours(2)); // now 09:00 -> slot starts now, still allowed
        await _service.CreateAsync(request, default);

        _bookings.Bookings.Clear();
        _clock.Advance(TimeSpan.FromMinutes(1)); // now 09:01 -> slot is in the past

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request, default));
        Assert.Contains("is in the past", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_UtcTimes_AreConvertedToOfficeTime()
    {
        var office = TimeZoneInfo.CreateCustomTimeZone("Office", TimeSpan.FromHours(2), "Office", "Office");
        _clock.SetLocalTimeZone(office);

        var request = Request(RoomA, "09:00", "10:00") with
        {
            StartTime = DateTime.SpecifyKind(At("07:00"), DateTimeKind.Utc),
            EndTime = DateTime.SpecifyKind(At("08:00"), DateTimeKind.Utc)
        };

        var result = await _service.CreateAsync(request, default);

        Assert.Equal(At("09:00"), result.StartTime);
        Assert.Equal(At("10:00"), result.EndTime);
    }

    [Fact]
    public async Task GetForRoomOnDateAsync_ReturnsThatDaysBookingsInOrder()
    {
        SeedBooking(RoomA, "14:00", "15:00");
        SeedBooking(RoomA, "09:00", "10:00");
        SeedBooking(RoomB, "11:00", "12:00");

        var result = await _service.GetForRoomOnDateAsync(RoomA, Day, default);

        Assert.Equal([At("09:00"), At("14:00")], result.Select(b => b.StartTime));
    }

    [Fact]
    public async Task GetForRoomOnDateAsync_UnknownRoom_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.GetForRoomOnDateAsync(UnknownRoom, Day, default));
    }

    [Fact]
    public async Task CreateAsync_ReturnsCancelToken_AndStoresOnlyItsHash()
    {
        var result = await _service.CreateAsync(Request(RoomA, "09:00", "10:00"), default);

        Assert.Matches("^[0-9a-f]{32}$", result.CancelToken);
        var stored = Assert.Single(_bookings.Bookings);
        Assert.NotEqual(result.CancelToken, stored.CancelTokenHash);
        Assert.Equal(CancelToken.Hash(result.CancelToken), stored.CancelTokenHash);
    }

    [Fact]
    public async Task CancelAsync_WithTheBookingsToken_RemovesIt()
    {
        var created = await _service.CreateAsync(Request(RoomA, "09:00", "10:00"), default);

        await _service.CancelAsync(created.Id, created.CancelToken, default);

        Assert.Empty(_bookings.Bookings);
        Assert.Equal(2, _unitOfWork.SaveCount); // one save to create, one to cancel
    }

    [Theory]
    [InlineData(null, "Only the person who made this booking can cancel it.")]
    [InlineData("   ", "Only the person who made this booking can cancel it.")]
    [InlineData("0123456789abcdef0123456789abcdef", "The cancel token does not match this booking.")]
    public async Task CancelAsync_WithoutTheRightToken_ThrowsForbiddenAndKeepsTheBooking(string? token, string expected)
    {
        var created = await _service.CreateAsync(Request(RoomA, "09:00", "10:00"), default);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => _service.CancelAsync(created.Id, token, default));

        Assert.StartsWith(expected, ex.Message);
        Assert.Single(_bookings.Bookings);
    }

    [Fact]
    public async Task CancelAsync_AnotherBookingsToken_IsRejected()
    {
        var mine = await _service.CreateAsync(Request(RoomA, "09:00", "10:00"), default);
        var theirs = await _service.CreateAsync(Request(RoomA, "10:00", "11:00"), default);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.CancelAsync(theirs.Id, mine.CancelToken, default));
        Assert.Equal(2, _bookings.Bookings.Count);
    }

    [Fact]
    public async Task CancelAsync_UnknownBooking_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.CancelAsync(42, "any-token", default));
    }
}
