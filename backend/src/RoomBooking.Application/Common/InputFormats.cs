namespace RoomBooking.Application.Common;

/// <summary>
/// How each input field should be written. Used both in "field is required" messages
/// and when a value can't be parsed, so the advice is always the same.
/// </summary>
public static class InputFormats
{
    public const string DateTime = "Use the format yyyy-MM-ddTHH:mm:ss, e.g. 2026-12-21T09:00:00.";
    public const string Date = "Use the format yyyy-MM-dd, e.g. 2026-12-21.";
    public const string RoomId = "Use the id of an existing room, e.g. 1.";

    private static readonly Dictionary<string, string> HintsByField = new(StringComparer.OrdinalIgnoreCase)
    {
        ["startTime"] = DateTime,
        ["endTime"] = DateTime,
        ["date"] = Date,
        ["roomId"] = RoomId,
        ["title"] = "Use text, e.g. \"Sprint planning\".",
        ["bookedBy"] = "Use text, e.g. your name or email address."
    };

    /// <summary>The advice for a field, e.g. "startTime" -> "Use the format yyyy-MM-ddTHH:mm:ss, ...".</summary>
    public static string HintFor(string field) =>
        HintsByField.TryGetValue(field, out var hint) ? hint : "Check the value and try again.";
}
