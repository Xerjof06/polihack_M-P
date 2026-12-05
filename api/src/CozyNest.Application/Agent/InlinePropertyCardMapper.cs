using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Agent;

public static class InlinePropertyCardMapper
{
    public static IReadOnlyList<InlinePropertyCardItem> BuildTopCards(
        IReadOnlyList<PropertyResponseDto> listings,
        int maxCount = 3)
    {
        if (listings.Count == 0 || maxCount <= 0)
        {
            return [];
        }

        return
        [
            .. listings
                .Take(maxCount)
                .Select(property => new InlinePropertyCardItem(
                    Id: property.Id,
                    Title: property.Title,
                    NeighborhoodName: property.NeighborhoodName,
                    Sqm: property.Sqm,
                    Floor: property.Floor,
                    Highlight: ResolveHighlight(property),
                    Mode: property.Mode,
                    Image: property.Images.Count > 0 ? property.Images[0] : string.Empty,
                    Price: property.Price,
                    Rooms: property.Rooms)),
        ];
    }

    private static string ResolveHighlight(PropertyResponseDto property)
    {
        if (property.VibeTags.Any(tag => string.Equals(tag, "modern", StringComparison.OrdinalIgnoreCase)))
        {
            return "Mobilat modern";
        }

        if (string.Equals(property.HeatingType, HeatingTypes.CentralOwn, StringComparison.OrdinalIgnoreCase))
        {
            return "Centrală proprie";
        }

        if (property.VibeTags.Any(tag => string.Equals(tag, "scandinavian", StringComparison.OrdinalIgnoreCase)))
        {
            return "Stil scandinav";
        }

        if (property.WorkFromHomeReady)
        {
            return "Birou WFH";
        }

        if (property.PetFriendly)
        {
            return "Pet-friendly";
        }

        return "Luminos & cozy";
    }
}

