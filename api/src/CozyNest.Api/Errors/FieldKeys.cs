using System.Text.Json;
using System.Text.RegularExpressions;

namespace CozyNest.Api.Errors;

internal static partial class FieldKeys
{
    public const string Body = "$";

    public static string Strict(string key)
    {
        if (string.IsNullOrEmpty(key) || MemberPath().Match(key) is not { Success: true, Index: 0 } match || match.Length != key.Length)
        {
            throw new ArgumentException("A field key is a JSON member path.", nameof(key));
        }

        return ToCamelCase(key);
    }

    public static string Lenient(string key)
    {
        Match match = MemberPath().Match(key);

        return match is { Success: true, Index: 0 } ? ToCamelCase(match.Value) : Body;
    }

    private static string ToCamelCase(string path) =>
        string.Join('.', path.Split('.').Select(SegmentToCamelCase));

    private static string SegmentToCamelCase(string segment)
    {
        int nameLength = segment.IndexOf('[', StringComparison.Ordinal);

        return nameLength < 0
            ? JsonNamingPolicy.CamelCase.ConvertName(segment)
            : JsonNamingPolicy.CamelCase.ConvertName(segment[..nameLength]) + segment[nameLength..];
    }

    [GeneratedRegex(@"[A-Za-z][A-Za-z0-9]*(\[[0-9]+\])*(\.[A-Za-z][A-Za-z0-9]*(\[[0-9]+\])*)*", RegexOptions.CultureInvariant)]
    private static partial Regex MemberPath();
}
