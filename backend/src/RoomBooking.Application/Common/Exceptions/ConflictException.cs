namespace RoomBooking.Application.Common.Exceptions;

/// <summary>The request clashes with existing data (an overlapping booking). Mapped to 409 Conflict.</summary>
public sealed class ConflictException(string message) : Exception(message);
