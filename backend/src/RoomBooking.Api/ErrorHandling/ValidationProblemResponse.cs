using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using RoomBooking.Application.Common;

namespace RoomBooking.Api.ErrorHandling;

/// <summary>
/// Builds the 400 response for invalid input (missing fields, wrong formats, bad JSON).
/// The framework reports unreadable values as "$.startTime: The input was not valid.";
/// this turns them into "startTime: startTime is not in a valid format. Use the format ...",
/// so every message says what is wrong and how to fix it.
/// </summary>
public static class ValidationProblemResponse
{
    /// <summary>
    /// Ending of the model binding message for unparseable query/route values (e.g. ?date=abc).
    /// The binder doesn't pass the field name to that message, so it is completed here.
    /// </summary>
    public const string UnreadableValueSuffix = "is not in a valid format.";

    public static IActionResult Create(ActionContext context)
    {
        var errors = new ModelStateDictionary();

        foreach (var (key, entry) in context.ModelState)
        {
            foreach (var error in entry.Errors)
            {
                var (field, message) = Describe(key, entry, error);
                errors.AddModelError(field, message);
            }
        }

        var problemDetailsFactory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = problemDetailsFactory.CreateValidationProblemDetails(
            context.HttpContext,
            errors,
            StatusCodes.Status400BadRequest,
            title: "Some fields are missing or invalid.",
            detail: "Fix the fields listed under 'errors' and send the request again.");

        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }

    private static (string Field, string Message) Describe(string key, ModelStateEntry entry, ModelError error)
    {
        // Errors from the JSON reader have keys like "$.startTime" (or "$" / "" for the whole body).
        if (key.StartsWith('$') || key.Length == 0)
        {
            var field = key.TrimStart('$', '.');
            var isWrongValueType = error.Exception is JsonException json
                                   && json.Message.Contains("could not be converted", StringComparison.Ordinal);

            if (field.Length > 0 && isWrongValueType)
                return (field, $"{field} is not in a valid format. {InputFormats.HintFor(field)}");

            return ("body", error.ErrorMessage.Contains("non-empty", StringComparison.OrdinalIgnoreCase)
                ? "The request body is empty. Send a JSON object with roomId, title, bookedBy, startTime and endTime."
                : "The request body is not valid JSON. Check for missing quotes, commas or braces.");
        }

        // Query/route values that couldn't be parsed, e.g. ?date=19-12-2026.
        if (error.ErrorMessage.EndsWith(UnreadableValueSuffix, StringComparison.Ordinal))
            return (key, $"'{entry.AttemptedValue}' is not a valid {key}. {InputFormats.HintFor(key)}");

        // Data annotation messages are already written for the user.
        return (key, error.ErrorMessage);
    }
}
