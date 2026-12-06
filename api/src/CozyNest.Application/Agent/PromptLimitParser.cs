using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CozyNest.Application.Agent;

public static partial class PromptLimitParser
{
    public const int DefaultCardLimit = 3;
    public const int MaxRequestedLimit = 20;

    public static int? TryExtractRequestedCount(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return null;
        }

        string normalized = Normalize(prompt);

        if (SingularRegex().IsMatch(normalized))
        {
            return 1;
        }

        Match numericBeforeNoun = NumericBeforeNounRegex().Match(normalized);

        if (TryParsePositiveLimit(numericBeforeNoun, out int nounCount))
        {
            return nounCount;
        }

        Match topMatch = TopCountRegex().Match(normalized);

        if (TryParsePositiveLimit(topMatch, out int topCount))
        {
            return topCount;
        }

        Match verbCountMatch = VerbCountRegex().Match(normalized);

        if (TryParsePositiveLimit(verbCountMatch, out int verbCount))
        {
            return verbCount;
        }

        Match wordBeforeNoun = WordBeforeNounRegex().Match(normalized);

        if (wordBeforeNoun.Success && TryMapWordCount(wordBeforeNoun.Groups[1].Value, out int wordNounCount))
        {
            return wordNounCount;
        }

        Match verbWordMatch = VerbWordCountRegex().Match(normalized);

        if (verbWordMatch.Success && TryMapWordCount(verbWordMatch.Groups[1].Value, out int verbWordCount))
        {
            return verbWordCount;
        }

        return null;
    }

    private static bool TryParsePositiveLimit(Match match, out int limit)
    {
        limit = 0;

        if (!match.Success
            || !int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            || parsed <= 0)
        {
            return false;
        }

        limit = Math.Clamp(parsed, 1, MaxRequestedLimit);

        return true;
    }

    private static bool TryMapWordCount(string word, out int count)
    {
        count = word switch
        {
            "doi" or "doua" => 2,
            "trei" => 3,
            "patru" => 4,
            "cinci" => 5,
            "sase" => 6,
            "sapte" => 7,
            "opt" => 8,
            "noua" => 9,
            "zece" => 10,
            _ => 0,
        };

        return count > 0;
    }

    private static string Normalize(string value)
    {
        string decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (char ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(ch));
            }
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"\b(?:un singur|o singura)\b", RegexOptions.CultureInvariant)]
    private static partial Regex SingularRegex();

    [GeneratedRegex(
        @"\b(\d{1,2})\s+(?:apartament\w*|locuint\w*|proprietat\w*|cas[ae]\w*|garsonier\w*|studi\w*|optiun\w*|ofert\w*|recomandar\w*|rezultat\w*|chiri\w*|anunt\w*|imobil\w*)\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex NumericBeforeNounRegex();

    [GeneratedRegex(
        @"\b(?:top|primele|primii)\s+(\d{1,2})\b(?!\s*(?:camer|eur|euro|€|ron|lei|mp\b|m2\b))",
        RegexOptions.CultureInvariant)]
    private static partial Regex TopCountRegex();

    [GeneratedRegex(
        @"\b(?:arata(?:-mi)?|da(?:-mi)?|afiseaza(?:-mi)?|recomanda(?:-mi)?|gaseste(?:-mi)?|cauta(?:-mi)?|vreau|doresc)\s+(\d{1,2})\b(?!\s*(?:camer|eur|euro|€|ron|lei|mp\b|m2\b))",
        RegexOptions.CultureInvariant)]
    private static partial Regex VerbCountRegex();

    [GeneratedRegex(
        @"\b(doi|doua|trei|patru|cinci|sase|sapte|opt|noua|zece)\s+(?:apartament\w*|locuint\w*|proprietat\w*|cas[ae]\w*|garsonier\w*|studi\w*|optiun\w*|ofert\w*|recomandar\w*|rezultat\w*|chiri\w*|anunt\w*|imobil\w*)\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex WordBeforeNounRegex();

    [GeneratedRegex(
        @"\b(?:arata(?:-mi)?|da(?:-mi)?|afiseaza(?:-mi)?|recomanda(?:-mi)?|gaseste(?:-mi)?|cauta(?:-mi)?|vreau|doresc)\s+(doi|doua|trei|patru|cinci|sase|sapte|opt|noua|zece)\b(?!\s*camer)",
        RegexOptions.CultureInvariant)]
    private static partial Regex VerbWordCountRegex();
}
