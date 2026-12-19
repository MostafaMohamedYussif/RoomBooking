using System.Security.Cryptography;
using System.Text;

namespace RoomBooking.Application.Bookings;

/// <summary>
/// There are no user accounts, so a booking is protected by a secret token instead:
/// the token is returned once, to whoever created the booking, and is needed to cancel it.
/// Only a SHA-256 hash is stored, so a leaked database can't be used to cancel bookings.
/// </summary>
public static class CancelToken
{
    public const string HeaderName = "X-Cancel-Token";

    /// <summary>A new random token: 32 hex characters (128 bits).</summary>
    public static string Generate() => RandomNumberGenerator.GetHexString(32, lowercase: true);

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>Compares in constant time, so response timing reveals nothing about the stored hash.</summary>
    public static bool Matches(string token, string storedHash) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Hash(token)),
            Encoding.ASCII.GetBytes(storedHash));
}
