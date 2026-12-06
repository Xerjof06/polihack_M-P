using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using CozyNest.Application.RealEstate;
using CozyNest.Domain.Leads;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Leads;

internal static partial class LeadDeterministicQualifier
{
    public static LeadQualificationResult Qualify(
        PropertyListing property,
        Neighborhood neighborhood,
        CreateLeadRequestDto request,
        IReadOnlyList<LeadChatMessage> transcript)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(neighborhood);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(transcript);

        string combinedUserText = string.Join(
            ' ',
            transcript
                .Where(m => string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase))
                .Select(m => m.Content)
                .Append(request.ClientNote ?? string.Empty));

        string normalized = Normalize(combinedUserText);
        PropertyFilterQuery? filters = request.ActiveFilters;

        decimal? budgetMax = ExtractBudgetMax(normalized, filters, property);
        int? desiredRooms = ExtractDesiredRooms(normalized, filters, property);
        string? moveIn = ExtractMoveInTimeline(request.PreferredMoveIn, normalized);
        IReadOnlyList<string> preferences = ExtractPreferences(normalized, filters, property);
        int matchScore = ComputeMatchScore(property, neighborhood, filters, budgetMax, desiredRooms, normalized);
        string readinessLabel = ResolveReadiness(request, moveIn, transcript.Count);
        string summary = BuildTwoSentenceSummary(
            request.ClientName,
            property,
            neighborhood,
            budgetMax,
            desiredRooms,
            moveIn,
            preferences,
            transcript.Count);

        return new LeadQualificationResult(
            BudgetMaxEur: budgetMax,
            DesiredRooms: desiredRooms,
            MoveInTimeline: moveIn,
            KeyPreferences: preferences,
            ReadinessLabel: readinessLabel,
            MatchScore: matchScore,
            Summary: summary);
    }

    private static decimal? ExtractBudgetMax(
        string normalizedText,
        PropertyFilterQuery? filters,
        PropertyListing property)
    {
        if (filters?.MaxPrice is > 0)
        {
            return filters.MaxPrice.Value;
        }

        Match match = BudgetRegex().Match(normalizedText);

        if (match.Success
            && decimal.TryParse(
                match.Groups["amount"].Value.Replace(".", string.Empty, StringComparison.Ordinal),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal parsed)
            && parsed > 0)
        {
            if (string.Equals(property.Mode, ListingModes.Buy, StringComparison.Ordinal) && parsed < 1000)
            {
                return parsed * 1000m;
            }

            return parsed;
        }

        return property.Price;
    }

    private static int? ExtractDesiredRooms(
        string normalizedText,
        PropertyFilterQuery? filters,
        PropertyListing property)
    {
        if (filters?.Rooms is > 0)
        {
            return filters.Rooms.Value;
        }

        if (normalizedText.Contains("garsonier", StringComparison.Ordinal)
            || normalizedText.Contains("studio", StringComparison.Ordinal)
            || normalizedText.Contains("1 camer", StringComparison.Ordinal))
        {
            return 1;
        }

        Match match = RoomsRegex().Match(normalizedText);

        if (match.Success
            && int.TryParse(match.Groups["count"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rooms)
            && rooms is >= 1 and <= 6)
        {
            return rooms;
        }

        return property.Rooms;
    }

    private static string? ExtractMoveInTimeline(string? preferredMoveIn, string normalizedText)
    {
        if (!string.IsNullOrWhiteSpace(preferredMoveIn))
        {
            return preferredMoveIn.Trim();
        }

        if (normalizedText.Contains("imediat", StringComparison.Ordinal)
            || normalizedText.Contains("urgent", StringComparison.Ordinal)
            || normalizedText.Contains("luna aceasta", StringComparison.Ordinal))
        {
            return "Imediat";
        }

        if (normalizedText.Contains("luna viitoare", StringComparison.Ordinal))
        {
            return "Luna viitoare";
        }

        Match monthMatch = MonthMoveInRegex().Match(normalizedText);

        return monthMatch.Success ? monthMatch.Value.Trim() : null;
    }

    private static IReadOnlyList<string> ExtractPreferences(
        string normalizedText,
        PropertyFilterQuery? filters,
        PropertyListing property)
    {
        List<string> prefs = [];

        if (filters?.PetFriendly == true || normalizedText.Contains("pet", StringComparison.Ordinal) || normalizedText.Contains("animal", StringComparison.Ordinal))
        {
            prefs.Add("Pet-friendly");
        }

        if (filters?.CentralHeatingOnly == true || normalizedText.Contains("central", StringComparison.Ordinal))
        {
            prefs.Add("Centrală proprie");
        }

        if (filters?.WorkFromHomeReady == true || normalizedText.Contains("birou", StringComparison.Ordinal) || normalizedText.Contains("wfh", StringComparison.Ordinal))
        {
            prefs.Add("Birou WFH");
        }

        if (normalizedText.Contains("parc", StringComparison.Ordinal))
        {
            prefs.Add("Aproape de parc");
        }

        if (normalizedText.Contains("balcon", StringComparison.Ordinal) || normalizedText.Contains("teras", StringComparison.Ordinal))
        {
            prefs.Add("Balcon / terasă");
        }

        if (normalizedText.Contains("linist", StringComparison.Ordinal))
        {
            prefs.Add("Zonă liniștită");
        }

        if (normalizedText.Contains("modern", StringComparison.Ordinal) || normalizedText.Contains("scandinav", StringComparison.Ordinal))
        {
            prefs.Add("Mobilat modern");
        }

        if (normalizedText.Contains("lift", StringComparison.Ordinal))
        {
            prefs.Add("Cu lift");
        }

        if (normalizedText.Contains("geam la baie", StringComparison.Ordinal) || normalizedText.Contains("baie cu geam", StringComparison.Ordinal))
        {
            prefs.Add("Baie cu geam");
        }

        if (prefs.Count == 0)
        {
            if (property.HeatingType == HeatingTypes.CentralOwn)
            {
                prefs.Add("Centrală proprie");
            }

            if (property.PetFriendly)
            {
                prefs.Add("Pet-friendly");
            }

            if (property.WorkFromHomeReady)
            {
                prefs.Add("Birou WFH");
            }
        }

        return [.. prefs.Distinct(StringComparer.OrdinalIgnoreCase).Take(6)];
    }

    private static int ComputeMatchScore(
        PropertyListing property,
        Neighborhood neighborhood,
        PropertyFilterQuery? filters,
        decimal? budgetMax,
        int? desiredRooms,
        string normalizedText)
    {
        int score = 74;

        if (budgetMax is > 0)
        {
            decimal ratio = property.Price / budgetMax.Value;

            score += ratio switch
            {
                <= 0.95m => 12,
                <= 1.05m => 8,
                <= 1.15m => 2,
                _ => -8,
            };
        }

        if (desiredRooms is > 0)
        {
            score += property.Rooms == desiredRooms.Value ? 8 : -6;
        }

        if (filters?.PetFriendly == true || normalizedText.Contains("pet", StringComparison.Ordinal))
        {
            score += property.PetFriendly ? 5 : -10;
        }

        if (filters?.CentralHeatingOnly == true || normalizedText.Contains("central", StringComparison.Ordinal))
        {
            score += string.Equals(property.HeatingType, HeatingTypes.CentralOwn, StringComparison.Ordinal) ? 4 : -6;
        }

        if (filters?.WorkFromHomeReady == true || normalizedText.Contains("birou", StringComparison.Ordinal) || normalizedText.Contains("wfh", StringComparison.Ordinal))
        {
            score += property.WorkFromHomeReady ? 4 : -5;
        }

        if (!string.IsNullOrWhiteSpace(filters?.NeighborhoodId)
            && string.Equals(filters.NeighborhoodId, neighborhood.Id, StringComparison.OrdinalIgnoreCase))
        {
            score += 4;
        }

        if (property.RedFlags.Count > 0)
        {
            score -= 6;
        }

        return Math.Clamp(score, 52, 98);
    }

    private static string ResolveReadiness(CreateLeadRequestDto request, string? moveIn, int transcriptCount)
    {
        bool hasDirectContact = !string.IsNullOrWhiteSpace(request.ClientPhone);

        if (hasDirectContact && (!string.IsNullOrWhiteSpace(moveIn) || transcriptCount >= 2))
        {
            return "Gata de vizionare";
        }

        return hasDirectContact ? "Solicită contactare rapidă" : "Interes activ";
    }

    private static string BuildTwoSentenceSummary(
        string clientName,
        PropertyListing property,
        Neighborhood neighborhood,
        decimal? budgetMax,
        int? desiredRooms,
        string? moveIn,
        IReadOnlyList<string> preferences,
        int transcriptCount)
    {
        string firstName = clientName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Clientul";
        string modeWord = string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal) ? "închiriere" : "cumpărare";
        int rooms = desiredRooms ?? property.Rooms;
        string roomsPart = rooms == 1 ? "1 cameră" : $"{rooms} camere";
        string budgetPart = budgetMax is > 0
            ? $" cu buget orientativ de {budgetMax.Value.ToString("0", CultureInfo.InvariantCulture)} €"
            : string.Empty;
        string moveInPart = !string.IsNullOrWhiteSpace(moveIn)
            ? $" și termen de mutare „{moveIn}”"
            : string.Empty;

        string sentenceOne = $"{firstName} caută o locuință de {modeWord} cu {roomsPart} în zona {neighborhood.Name}{budgetPart}{moveInPart}.";

        string prefsText = preferences.Count > 0
            ? $"Prioritățile identificate sunt {string.Join(", ", preferences.Take(3)).ToLowerInvariant()}"
            : $"A selectat direct proprietatea „{property.Title}”";
        string chatNote = transcriptCount > 0
            ? $" pe baza conversației cu asistentul ({transcriptCount} mesaje)."
            : " și dorește programarea unei vizionări.";

        string sentenceTwo = $"{prefsText}{chatNote}";

        return $"{sentenceOne} {sentenceTwo}";
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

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

    [GeneratedRegex(@"(?:sub|maxim|max|pana la|buget(?:\s+de)?)\s*(?<amount>\d{3,6}(?:\.\d{3})?)", RegexOptions.CultureInvariant)]
    private static partial Regex BudgetRegex();

    [GeneratedRegex(@"(?<count>[1-4])\s*camer", RegexOptions.CultureInvariant)]
    private static partial Regex RoomsRegex();

    [GeneratedRegex(@"(?:din\s+|in\s+|luna\s+)?(?:ianuarie|februarie|martie|aprilie|mai|iunie|iulie|august|septembrie|octombrie|noiembrie|decembrie)", RegexOptions.CultureInvariant)]
    private static partial Regex MonthMoveInRegex();
}
