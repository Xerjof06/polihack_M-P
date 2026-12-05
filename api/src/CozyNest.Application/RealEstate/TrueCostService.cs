using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

internal sealed class TrueCostService : ITrueCostService
{
    public TrueCostBreakdownDto Calculate(PropertyListing listing, Neighborhood neighborhood)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(neighborhood);

        PropertyListing property = listing;

        decimal pricePerSqm = Math.Round(property.Price / property.Sqm, 0);
        string upcomingSummary = neighborhood.UpcomingProjects.Count > 0
            ? string.Join(" • ", neighborhood.UpcomingProjects)
            : "Zonă urbană stabilă fără șantiere majore anunțate.";

        if (string.Equals(property.Mode, ListingModes.Rent, StringComparison.Ordinal))
        {
            decimal heatingRatePerSqm = property.HeatingType switch
            {
                HeatingTypes.CentralOwn => 1.35m,
                HeatingTypes.District => 1.95m,
                _ => 3.40m,
            };

            decimal insulationMultiplier = property.Insulated ? 1.00m : 1.45m;
            decimal winterUtilities = Math.Round((property.Sqm * heatingRatePerSqm * insulationMultiplier) + 45m, 0);
            decimal totalMonthly = property.Price + winterUtilities;
            decimal deposit = property.Price;
            decimal agencyFee = Math.Round(property.Price * 0.50m, 0);
            decimal upfront = property.Price + deposit + agencyFee;

            return new TrueCostBreakdownDto(
                PropertyId: property.Id,
                Mode: property.Mode,
                MonthlyRent: property.Price,
                EstimatedWinterUtilities: winterUtilities,
                TotalMonthlyRentCost: totalMonthly,
                Deposit: deposit,
                AgencyFee: agencyFee,
                UpfrontMoveInCost: upfront,
                PricePerSqm: pricePerSqm,
                EstimatedRenovationCost: 0m,
                DevelopmentPotentialScore: neighborhood.DevelopmentPotentialScore,
                UpcomingProjectsSummary: upcomingSummary);
        }

        decimal renovationCost = ResolveRenovationCost(property);

        return new TrueCostBreakdownDto(
            PropertyId: property.Id,
            Mode: property.Mode,
            MonthlyRent: 0m,
            EstimatedWinterUtilities: 0m,
            TotalMonthlyRentCost: 0m,
            Deposit: 0m,
            AgencyFee: 0m,
            UpfrontMoveInCost: property.Price + renovationCost,
            PricePerSqm: pricePerSqm,
            EstimatedRenovationCost: renovationCost,
            DevelopmentPotentialScore: neighborhood.DevelopmentPotentialScore,
            UpcomingProjectsSummary: upcomingSummary);
    }

    private static decimal ResolveRenovationCost(PropertyListing property)
    {
        bool hasOutdatedVibe = property.VibeTags.Any(tag =>
            string.Equals(tag, "outdated-furniture", StringComparison.OrdinalIgnoreCase));

        if (hasOutdatedVibe || property.CozyScore <= 4)
        {
            return property.Sqm * 350m;
        }

        if (!property.Insulated || string.Equals(property.HeatingType, HeatingTypes.Electric, StringComparison.Ordinal))
        {
            return property.Sqm * 160m;
        }

        return 0m;
    }
}
