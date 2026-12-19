namespace RoomBooking.Application.Common.Exceptions;

/// <summary>The caller may not do this (e.g. cancel someone else's booking). Mapped to 403 Forbidden.</summary>
public sealed class ForbiddenException(string message) : Exception(message);
