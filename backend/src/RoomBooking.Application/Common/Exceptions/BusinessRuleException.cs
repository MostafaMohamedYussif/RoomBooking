namespace RoomBooking.Application.Common.Exceptions;

/// <summary>The request is well-formed but breaks a booking rule. Mapped to 400 Bad Request.</summary>
public sealed class BusinessRuleException(string message) : Exception(message);
