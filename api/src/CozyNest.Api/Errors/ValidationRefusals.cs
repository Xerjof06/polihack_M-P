using CozyNest.Application.Errors;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CozyNest.Api.Errors;

internal static class ValidationRefusals
{
    public static IActionResult FromModelState(ActionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        List<ParameterDescriptor> bodyParameters = BodyParameters(context.ActionDescriptor);
        HashSet<string> bodyNames = bodyParameters
            .Select(parameter => parameter.BindingInfo?.BinderModelName ?? parameter.Name)
            .ToHashSet(StringComparer.Ordinal);
        List<KeyValuePair<string, ErrorCode>> fields = IsBodyUnread(context, bodyParameters) && HasBodyLevelError(context.ModelState, bodyNames)
            ? [new(FieldKeys.Body, ErrorCode.UnreadableBody)]
            : FieldsOf(context.ModelState, bodyNames);

        return RefusalResults.Answer(StatusCodes.Status400BadRequest, ErrorCode.InvalidRequest, fields);
    }

    private static List<ParameterDescriptor> BodyParameters(ActionDescriptor action) =>
        [.. action.Parameters.Where(parameter => BindingSource.Body.Equals(parameter.BindingInfo?.BindingSource))];

    private static bool IsBodyUnread(ActionContext context, List<ParameterDescriptor> bodyParameters) =>
        context is ActionExecutingContext executing
        && bodyParameters.Any(parameter =>
            !executing.ActionArguments.TryGetValue(parameter.Name, out object? argument) || argument is null);

    private static bool HasBodyLevelError(ModelStateDictionary modelState, HashSet<string> bodyNames) =>
        modelState.Any(entry =>
            entry.Value is { Errors.Count: > 0 }
            && (entry.Key.Length == 0 || entry.Key.StartsWith('$') || bodyNames.Contains(entry.Key)));

    private static List<KeyValuePair<string, ErrorCode>> FieldsOf(ModelStateDictionary modelState, HashSet<string> bodyNames) =>
    [
        .. from entry in modelState
           where entry.Value is not null
           from error in entry.Value.Errors
           select new KeyValuePair<string, ErrorCode>(
               KeyOf(entry.Key, bodyNames),
               ValidationCodeMetadataProvider.CodeOf(error.ErrorMessage)),
    ];

    private static string KeyOf(string entryKey, HashSet<string> bodyNames) =>
        entryKey.Length == 0 || bodyNames.Contains(entryKey)
            ? FieldKeys.Body
            : FieldKeys.Lenient(WithoutBodyPrefix(entryKey, bodyNames));

    private static string WithoutBodyPrefix(string entryKey, HashSet<string> bodyNames)
    {
        int dot = entryKey.IndexOf('.', StringComparison.Ordinal);

        return dot > 0 && bodyNames.Contains(entryKey[..dot]) ? entryKey[(dot + 1)..] : entryKey;
    }
}
