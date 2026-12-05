using CozyNest.Application.Errors;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Errors;

public static class OutcomeResults
{
    public static ActionResult Ok<T>(Outcome<T> outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        if (outcome.Refusal is { } refusal)
        {
            return RefusalAnswer(refusal);
        }

        return outcome.Value is { } value
            ? new OkObjectResult(value)
            : new StatusCodeResult(StatusCodes.Status401Unauthorized);
    }

    public static ActionResult Ok(Refusal? refusal) => refusal is null ? new OkResult() : RefusalAnswer(refusal);

    private static ObjectResult RefusalAnswer(Refusal refusal)
    {
        IReadOnlyList<KeyValuePair<string, ErrorCode>> fields = RefusalResults.CheckedFields(refusal);

        return RefusalResults.Answer(StatusCodes.Status422UnprocessableEntity, refusal.Code, fields);
    }
}
