using System.ComponentModel.DataAnnotations;
using RoomBooking.Application.Common;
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
    /// <summary>The room to book, e.g. 1.</summary>
    [Required(ErrorMessage = "roomId is required. " + InputFormats.RoomId)]
    [Range(1, int.MaxValue, ErrorMessage = "roomId must be a positive number. " + InputFormats.RoomId)]
    public int? RoomId { get; init; }

    /// <summary>What the meeting is about, e.g. "Sprint planning".</summary>
    [Required(ErrorMessage = "title is required. Give the meeting a short name, e.g. \"Sprint planning\".")]
    [StringLength(BookingPolicy.TitleMaxLength, ErrorMessage = "title can be at most {1} characters. Use a shorter title.")]
    public string? Title { get; init; }

    /// <summary>Who is booking: a name or an email address.</summary>
    [Required(ErrorMessage = "bookedBy is required. Enter your name or email address.")]
    [StringLength(BookingPolicy.BookedByMaxLength, ErrorMessage = "bookedBy can be at most {1} characters. Use a shorter name or email address.")]
    public string? BookedBy { get; init; }

    /// <summary>Office local time, e.g. 2026-12-21T09:00:00.</summary>
    [Required(ErrorMessage = "startTime is required. " + InputFormats.DateTime)]
    public DateTime? StartTime { get; init; }

    /// <summary>Office local time, e.g. 2026-12-21T10:00:00.</summary>
    [Required(ErrorMessage = "endTime is required. " + InputFormats.DateTime)]
    public DateTime? EndTime { get; init; }
}
