using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.Bookings;
using RoomBooking.Application.Common;
using RoomBooking.Application.Rooms;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(IRoomService roomService, IBookingService bookingService) : ControllerBase
{
    /// <summary>Lists all meeting rooms.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoomResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Ok(await roomService.GetAllAsync(cancellationToken));

    /// <summary>Lists a room's bookings for one day, ordered by start time.</summary>
    /// <param name="id">The room id.</param>
    /// <param name="date">The day to show, in yyyy-MM-dd format.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects.</param>
    [HttpGet("{id:int}/bookings")]
    [ProducesResponseType<IReadOnlyList<BookingResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBookings(
        int id,
        [FromQuery, Required(ErrorMessage = "date is required. " + InputFormats.Date)] DateOnly? date,
        CancellationToken cancellationToken) =>
        Ok(await bookingService.GetForRoomOnDateAsync(id, date!.Value, cancellationToken));
}
