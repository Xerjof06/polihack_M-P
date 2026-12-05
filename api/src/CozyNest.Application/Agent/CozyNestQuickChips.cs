using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Agent;

public static class CozyNestQuickChips
{
    public static IReadOnlyList<QuickChipItem> ForSearch(string mode) =>
    [
        new("chip-central", "Doar centrală proprie", "Filtrează doar apartamente cu centrală proprie", "flame"),
        new("chip-pet", "Pet-friendly", "Arată doar opțiuni pet-friendly", "heart"),
        new("chip-budget-600", "Buget max 600 €", "Caută apartament până la 600 EUR", "sliders"),
        new(
            "chip-price",
            string.Equals(mode, ListingModes.Rent, StringComparison.Ordinal)
                ? "Analiză preț & iarnă"
                : string.Equals(mode, ListingModes.Buy, StringComparison.Ordinal)
                    ? "Analiză preț & renovare"
                    : "Analiză preț & cost real",
            "Analizează prețul corect și costurile reale",
            "scale"),
    ];

    public static IReadOnlyList<QuickChipItem> ForInspiration() =>
    [
        new("chip-central", "Doar centrală proprie", "Filtrează doar cu centrală proprie", "flame"),
        new("chip-pet", "Pet-friendly", "Arată doar apartamente pet-friendly", "heart"),
        new("chip-analyze", "Verifică prețul primului", "Analizează prețul corect pentru primul apartament", "scale"),
    ];

    public static IReadOnlyList<QuickChipItem> ForAnalysis(string neighborhoodName) =>
    [
        new("chip-book", "Programează vizionare", "Pregătește programarea vizionării pentru acest apartament", "calendar"),
        new("chip-compare", "Compară cu altă opțiune", "Compară primele două apartamente", "columns"),
        new("chip-neighborhood", "Potențial cartier", $"Analizează cartierul {neighborhoodName}", "map"),
    ];

    public static IReadOnlyList<QuickChipItem> ForComparison() =>
    [
        new("chip-book-best", "Programează la cel mai avantajos", "Programează vizionare pentru cel mai avantajos apartament", "calendar"),
        new("chip-back-grid", "Înapoi la listă", "Arată toate apartamentele cozy", "grid"),
    ];
}

