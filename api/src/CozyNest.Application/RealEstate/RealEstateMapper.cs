using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

internal static class RealEstateMapper
{
    public static NeighborhoodResponseDto ToDto(Neighborhood neighborhood) =>
        new(
            Id: neighborhood.Id,
            Name: neighborhood.Name,
            City: neighborhood.City,
            AvgRentPerSqm: neighborhood.AvgRentPerSqm,
            AvgBuyPerSqm: neighborhood.AvgBuyPerSqm,
            DevelopmentPotentialScore: neighborhood.DevelopmentPotentialScore,
            QuietnessScore: neighborhood.QuietnessScore,
            TransitScore: neighborhood.TransitScore,
            UpcomingProjects: neighborhood.UpcomingProjects);

    public static PropertyResponseDto ToDto(
        PropertyListing property,
        Neighborhood neighborhood,
        FairPriceAnalysisDto fairPrice,
        IReadOnlyList<string>? requestedVibeTags = null) =>
        new(
            Id: property.Id,
            Title: property.Title,
            Mode: property.Mode,
            Price: property.Price,
            Sqm: property.Sqm,
            Rooms: property.Rooms,
            Floor: property.Floor,
            TotalFloors: property.TotalFloors,
            HasElevator: property.HasElevator,
            BuildYear: property.BuildYear,
            NeighborhoodId: property.NeighborhoodId,
            NeighborhoodName: neighborhood.Name,
            Address: property.Address,
            Lat: property.Lat,
            Lng: property.Lng,
            HeatingType: property.HeatingType,
            Insulated: property.Insulated,
            PetFriendly: property.PetFriendly,
            WorkFromHomeReady: property.WorkFromHomeReady,
            NaturalLightScore: property.NaturalLightScore,
            CozyScore: property.CozyScore,
            VibeTags: property.VibeTags,
            Images: property.Images,
            Description: property.Description,
            RedFlags: property.RedFlags,
            OwnerContact: property.OwnerContact,
            VibeMatchPercent: ComputeVibeMatchPercent(property, requestedVibeTags),
            FairPriceVerdict: fairPrice.Verdict,
            DeltaPercent: fairPrice.DeltaPercent);

    public static int ComputeVibeMatchPercent(PropertyListing property, IReadOnlyList<string>? requestedVibeTags)
    {
        int baseScore = (property.CozyScore * 5) + (property.NaturalLightScore * 3);

        if (requestedVibeTags is null || requestedVibeTags.Count == 0)
        {
            int bonus = property.VibeTags.Any(t => string.Equals(t, "outdated-furniture", StringComparison.OrdinalIgnoreCase))
                ? -22
                : 15;

            return Math.Clamp(baseScore + bonus, 24, 99);
        }

        int matches = requestedVibeTags.Count(requested =>
            property.VibeTags.Any(tag => string.Equals(tag, requested, StringComparison.OrdinalIgnoreCase)));

        int tagRatioScore = (int)Math.Round(((double)matches / requestedVibeTags.Count) * 35d, MidpointRounding.AwayFromZero);
        int penalty = property.VibeTags.Any(t => string.Equals(t, "outdated-furniture", StringComparison.OrdinalIgnoreCase))
            ? -25
            : 0;

        return Math.Clamp((baseScore * 65 / 80) + tagRatioScore + penalty, 18, 99);
    }
}
