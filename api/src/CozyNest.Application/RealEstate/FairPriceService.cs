using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

internal sealed class FairPriceService : IFairPriceService
{
    public FairPriceAnalysisDto Analyze(PropertyListing listing, Neighborhood neighborhood)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(neighborhood);

        PropertyListing property = listing;

        decimal baselinePerSqm = string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal)
            ? neighborhood.AvgRentPerSqm
            : neighborhood.AvgBuyPerSqm;

        decimal pricePerSqm = Math.Round(property.Price / property.Sqm, 2);
        List<string> factors =
        [
            $"Media cartierului {neighborhood.Name}: {baselinePerSqm:0.##} EUR/mp",
        ];

        decimal adjustmentSum = 0m;
        adjustmentSum += ApplyBuildYearAdjustment(property.BuildYear, factors);
        adjustmentSum += ApplyHeatingAdjustment(property.HeatingType, factors);
        adjustmentSum += ApplyFloorAndElevatorAdjustment(property, factors);
        adjustmentSum += ApplyInsulationAdjustment(property.Insulated, factors);
        adjustmentSum += ApplyVibeAndConditionAdjustment(property, factors);

        decimal multiplier = Math.Max(0.65m, 1m + adjustmentSum);
        decimal rawExpected = baselinePerSqm * property.Sqm * multiplier;
        decimal expectedFairPrice = string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal)
            ? Math.Round(rawExpected, 0)
            : Math.Round(rawExpected / 500m, 0) * 500m;

        decimal deltaPercent = expectedFairPrice > 0m
            ? Math.Round(((property.Price - expectedFairPrice) / expectedFairPrice) * 100m, 1)
            : 0m;

        string verdict = ResolveVerdict(property, deltaPercent);
        decimal negotiationTarget = ResolveNegotiationTarget(property, expectedFairPrice, verdict);
        string negotiationArgument = BuildNegotiationArgument(property, neighborhood, expectedFairPrice, deltaPercent, verdict, negotiationTarget);

        return new FairPriceAnalysisDto(
            PropertyId: property.Id,
            ListingPrice: property.Price,
            PricePerSqm: pricePerSqm,
            NeighborhoodMedianPerSqm: baselinePerSqm,
            ExpectedFairPrice: expectedFairPrice,
            Verdict: verdict,
            DeltaPercent: deltaPercent,
            SuggestedNegotiationTarget: negotiationTarget,
            NegotiationArgument: negotiationArgument,
            ReasoningFactors: factors);
    }

    private static decimal ApplyBuildYearAdjustment(int buildYear, List<string> factors)
    {
        if (buildYear >= 2020)
        {
            factors.Add("Construcție nouă (2020+): +8%");

            return 0.08m;
        }

        if (buildYear >= 2010)
        {
            factors.Add("Imobil modern (2010–2019): +4%");

            return 0.04m;
        }

        if (buildYear < 1985)
        {
            factors.Add("Imobil vechi (înainte de 1985): -6%");

            return -0.06m;
        }

        return 0m;
    }

    private static decimal ApplyHeatingAdjustment(string heatingType, List<string> factors)
    {
        if (string.Equals(heatingType, HeatingTypes.CentralOwn, StringComparison.Ordinal))
        {
            factors.Add("Centrală termică proprie: +5%");

            return 0.05m;
        }

        if (string.Equals(heatingType, HeatingTypes.Electric, StringComparison.Ordinal))
        {
            factors.Add("Încălzire electrică costisitoare iarna: -7%");

            return -0.07m;
        }

        factors.Add("Încălzire centralizată (termoficare): 0%");

        return 0m;
    }

    private static decimal ApplyFloorAndElevatorAdjustment(PropertyListing property, List<string> factors)
    {
        if (property.Floor >= 4 && !property.HasElevator)
        {
            factors.Add($"Etaj {property.Floor} fără lift: -9%");

            return -0.09m;
        }

        bool isHouse = property.TotalFloors <= 2 && property.Rooms >= 4;

        if (property.Floor == 0 && !isHouse)
        {
            factors.Add("Poziționare la parter: -4%");

            return -0.04m;
        }

        if (property.HasElevator && property.Floor >= 2)
        {
            factors.Add("Bloc dotat cu lift: +2%");

            return 0.02m;
        }

        return 0m;
    }

    private static decimal ApplyInsulationAdjustment(bool insulated, List<string> factors)
    {
        if (insulated)
        {
            factors.Add("Bloc termoizolat: +3%");

            return 0.03m;
        }

        factors.Add("Lipsă termoizolație exterioară: -5%");

        return -0.05m;
    }

    private static decimal ApplyVibeAndConditionAdjustment(PropertyListing property, List<string> factors)
    {
        decimal adjustment = 0m;

        if (property.VibeTags.Any(tag => string.Equals(tag, "outdated-furniture", StringComparison.OrdinalIgnoreCase)))
        {
            adjustment -= 0.10m;
            factors.Add("Mobilier învechit (necesită reîmprospătare): -10%");
        }
        else if (property.VibeTags.Any(tag =>
                     string.Equals(tag, "scandinavian", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(tag, "modern", StringComparison.OrdinalIgnoreCase)))
        {
            adjustment += 0.05m;
            factors.Add("Finisaje scandinave / moderne: +5%");
        }

        if (property.CozyScore >= 8)
        {
            adjustment += 0.04m;
            factors.Add($"Scor cozy ridicat ({property.CozyScore}/10): +4%");
        }

        return adjustment;
    }

    private static string ResolveVerdict(PropertyListing property, decimal deltaPercent)
    {
        bool isHighWalkupWithoutCentralOwn = property.Floor >= 4
            && !property.HasElevator
            && !property.Insulated
            && !string.Equals(property.HeatingType, HeatingTypes.CentralOwn, StringComparison.Ordinal);

        if (property.RedFlags.Count >= 2
            || (property.Floor >= 4 && !property.HasElevator && string.Equals(property.HeatingType, HeatingTypes.Electric, StringComparison.Ordinal))
            || isHighWalkupWithoutCentralOwn)
        {
            return FairPriceVerdicts.SuspiciousRedFlags;
        }

        if (deltaPercent <= -5m)
        {
            return FairPriceVerdicts.GreatDeal;
        }

        if (deltaPercent <= 5m)
        {
            return FairPriceVerdicts.Fair;
        }

        if (deltaPercent <= 15m)
        {
            return FairPriceVerdicts.SlightlyOverpriced;
        }

        return FairPriceVerdicts.Overpriced;
    }

    private static decimal ResolveNegotiationTarget(PropertyListing property, decimal expectedFairPrice, string verdict)
    {
        if (string.Equals(verdict, FairPriceVerdicts.GreatDeal, StringComparison.Ordinal))
        {
            return property.Price;
        }

        if (string.Equals(verdict, FairPriceVerdicts.SuspiciousRedFlags, StringComparison.Ordinal))
        {
            decimal discounted = Math.Min(property.Price, expectedFairPrice) * 0.90m;

            return string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal)
                ? Math.Round(discounted, 0)
                : Math.Round(discounted / 500m, 0) * 500m;
        }

        if (string.Equals(verdict, FairPriceVerdicts.Fair, StringComparison.Ordinal))
        {
            decimal slightlyLower = property.Price * 0.96m;

            return string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal)
                ? Math.Round(slightlyLower, 0)
                : Math.Round(slightlyLower / 500m, 0) * 500m;
        }

        return expectedFairPrice;
    }

    private static string BuildNegotiationArgument(
        PropertyListing property,
        Neighborhood neighborhood,
        decimal expectedFairPrice,
        decimal deltaPercent,
        string verdict,
        decimal target)
    {
        string unit = string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal) ? "EUR/lună" : "EUR";

        string riskSummary = property.RedFlags.Count > 0
            ? string.Join("; ", property.RedFlags)
            : "etaj superior fără lift, izolație sau încălzire deficitară";

        return verdict switch
        {
            FairPriceVerdicts.SuspiciousRedFlags =>
                $"Atenție: proprietatea are semnale de risc ({riskSummary}). Dacă decizi să mergi mai departe, propune maxim {target:0} {unit} pentru a compensa costurile ascunse.",
            FairPriceVerdicts.SlightlyOverpriced or FairPriceVerdicts.Overpriced =>
                $"Prețul listat este cu {deltaPercent:+0.0;-0.0;0}% peste valoarea corectă estimată în {neighborhood.Name} ({expectedFairPrice:0} {unit}). Ai argument solid să negociezi spre {target:0} {unit}.",
            FairPriceVerdicts.GreatDeal =>
                $"Preț excelent ({deltaPercent:+0.0;-0.0;0}% sub valoarea estimată de {expectedFairPrice:0} {unit}). Merită să rezervi vizionarea rapid la {property.Price:0} {unit}.",
            _ =>
                $"Preț aliniat cu piața din {neighborhood.Name} (estimare corectă {expectedFairPrice:0} {unit}). Poți încerca o negociere politicoasă la {target:0} {unit} pentru contract pe termen lung.",
        };
    }
}
