using Microsoft.AspNetCore.Mvc;
using RoomBooking.Application.Bookings;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController(IBookingService bookingService) : ControllerBase
{
    /// <summary>Gets a single booking.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await bookingService.GetByIdAsync(id, cancellationToken));

    /// <summary>Books a room, if the slot follows the booking rules and is free.</summary>
    /// <remarks>The response includes a cancelToken. It is returned only once; keep it to cancel the booking.</remarks>
    [HttpPost]
    [ProducesResponseType<CreatedBookingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var booking = await bookingService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, booking);
    }

    /// <summary>Cancels a booking. Only the person who made it can: send its cancel token.</summary>
    /// <param name="id">The booking id.</param>
    /// <param name="cancelToken">The cancelToken returned when the booking was created.</param>
    /// <param name="cancellationToken">Cancelled when the client disconnects.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(
        int id,
        [FromHeader(Name = CancelToken.HeaderName)] string? cancelToken,
        CancellationToken cancellationToken)
    {
        await bookingService.CancelAsync(id, cancelToken, cancellationToken);
        return NoContent();
    }
}
