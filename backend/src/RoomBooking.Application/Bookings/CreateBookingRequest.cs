using System.ComponentModel.DataAnnotations;
using RoomBooking.Domain;

namespace RoomBooking.Application.Bookings;

/// <summary>
/// Input shape checks only (required fields, lengths). The booking rules themselves
/// are checked in <see cref="BookingService"/>.
/// Properties are nullable so a missing field is reported as "required"
/// instead of silently becoming 0 or 0001-01-01.
/// </summary>
public sealed record CreateBookingRequest
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "RoomId must be a positive number.")]
    public int? RoomId { get; init; }

    [Required]
    [StringLength(BookingPolicy.TitleMaxLength)]
    public string? Title { get; init; }

    [Required]
    [StringLength(BookingPolicy.BookedByMaxLength)]
    public string? BookedBy { get; init; }

    /// <summary>Office local time, e.g. 2026-12-21T09:00:00.</summary>
    [Required]
    public DateTime? StartTime { get; init; }

    /// <summary>Office local time, e.g. 2026-12-21T10:00:00.</summary>
    [Required]
    public DateTime? EndTime { get; init; }
}
