using CozyNest.Application.Errors;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Errors;

public static class RefusalResults
{
    public const string ContentType = "application/problem+json";

    internal static IReadOnlyList<KeyValuePair<string, ErrorCode>> CheckedFields(Refusal refusal)
    {
        ArgumentNullException.ThrowIfNull(refusal);
        ArgumentNullException.ThrowIfNull(refusal.Code, nameof(refusal));
        ArgumentNullException.ThrowIfNull(refusal.Fields, nameof(refusal));

        foreach (FieldError field in refusal.Fields)
        {
            ArgumentNullException.ThrowIfNull(field, nameof(refusal));
            ArgumentNullException.ThrowIfNull(field.Code, nameof(refusal));
        }

        return [.. refusal.Fields.Select(field => new KeyValuePair<string, ErrorCode>(FieldKeys.Strict(field.Field), field.Code))];
    }

    internal static ObjectResult Answer(int statusCode, ErrorCode code, IReadOnlyList<KeyValuePair<string, ErrorCode>> fields)
    {
        ProblemDetails body = fields.Count == 0
            ? new ProblemDetails { Status = statusCode }
            : BuildValidationBody(statusCode, fields);
        body.Extensions["code"] = code.Value;

        return new ObjectResult(body) { StatusCode = statusCode, ContentTypes = { ContentType } };
    }

    private static ValidationProblemDetails BuildValidationBody(int statusCode, IReadOnlyList<KeyValuePair<string, ErrorCode>> fields)
    {
        Dictionary<string, string[]> errors = fields
            .GroupBy(field => field.Key, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(field => field.Value.Value).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

        return new ValidationProblemDetails(errors) { Status = statusCode, Title = null };
    }
}
