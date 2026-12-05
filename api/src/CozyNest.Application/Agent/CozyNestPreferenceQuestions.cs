using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Agent;

public static class CozyNestPreferenceQuestions
{
    public static PreferenceQuestionCardPayload BuildForSearch(
        PropertyFilterQuery filters,
        int matchCount,
        IReadOnlyList<QuickChipItem>? compromiseChips = null)
    {
        ArgumentNullException.ThrowIfNull(filters);

        if (matchCount <= 1 && compromiseChips is { Count: > 0 })
        {
            List<PreferenceOptionItem> compromiseOptions =
            [
                .. compromiseChips
                    .Take(3)
                    .Select(chip => new PreferenceOptionItem(chip.Id, chip.Label, chip.Prompt)),
            ];

            if (compromiseOptions.Count < 2)
            {
                bool hasReset = compromiseOptions.Any(o => string.Equals(o.Id, "chip-reset-filters", StringComparison.OrdinalIgnoreCase));
                compromiseOptions.Add(hasReset
                    ? new("opt-all-cluj", "Vezi toate zonele din Cluj", "Resetează filtrul de cartier și caută în tot Clujul")
                    : new("chip-reset-filters", "Resetează filtrele", "Resetează filtrele și arată toate apartamentele"));
            }

            return new PreferenceQuestionCardPayload(
                Type: "PreferenceQuestionCard",
                QuestionId: "pref-compromise",
                Question: "Ce ajustare vrei să încercăm ca să deblocăm mai multe opțiuni?",
                Options: compromiseOptions);
        }

        if (string.IsNullOrWhiteSpace(filters.NeighborhoodId))
        {
            return new PreferenceQuestionCardPayload(
                Type: "PreferenceQuestionCard",
                QuestionId: "pref-neighborhood",
                Question: "Ce zonă din Cluj-Napoca preferi?",
                Options:
                [
                    new("opt-gheorgheni", "Gheorgheni (parc & verdeață)", "Caută apartamente în Gheorgheni"),
                    new("opt-zorilor", "Zorilor (liniștit)", "Caută apartamente în Zorilor"),
                    new("opt-centru", "Centru (aproape de tot)", "Caută apartamente în Centru"),
                ]);
        }

        if (filters.MaxPrice is null or <= 0)
        {
            bool isBuy = string.Equals(filters.Mode, ListingModes.Buy, StringComparison.OrdinalIgnoreCase);

            return new PreferenceQuestionCardPayload(
                Type: "PreferenceQuestionCard",
                QuestionId: "pref-budget",
                Question: "Ce buget maxim ți se potrivește?",
                Options: isBuy
                    ?
                    [
                        new("opt-buy-130", "Până la 130.000 €", "Caută apartamente de vânzare până la 130000 EUR"),
                        new("opt-buy-180", "Până la 180.000 €", "Caută apartamente de vânzare până la 180000 EUR"),
                        new("opt-buy-250", "Până la 250.000 €", "Caută apartamente de vânzare până la 250000 EUR"),
                    ]
                    :
                    [
                        new("opt-rent-550", "Până la 550 €", "Caută apartamente până la 550 EUR"),
                        new("opt-rent-700", "Până la 700 €", "Caută apartamente până la 700 EUR"),
                        new("opt-rent-900", "Până la 900 €", "Caută apartamente până la 900 EUR"),
                    ]);
        }

        return new PreferenceQuestionCardPayload(
            Type: "PreferenceQuestionCard",
            QuestionId: "pref-amenities",
            Question: "Ce dotare contează cel mai mult?",
            Options:
            [
                new("opt-central", "Centrală proprie", "Filtrează doar apartamente cu centrală proprie"),
                new("opt-wfh", "Birou WFH", "Vreau apartament pregătit pentru work-from-home"),
                new("opt-pet", "Pet-friendly", "Arată doar opțiuni pet-friendly"),
            ]);
    }
}

