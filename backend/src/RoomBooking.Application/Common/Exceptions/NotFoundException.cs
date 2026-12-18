namespace RoomBooking.Application.Common.Exceptions;

/// <summary>The requested room or booking does not exist. Mapped to 404 Not Found.</summary>
public sealed class NotFoundException(string message) : Exception(message);
