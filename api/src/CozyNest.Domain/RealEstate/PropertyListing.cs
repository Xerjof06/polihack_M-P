namespace CozyNest.Domain.RealEstate;

public sealed class PropertyListing
{
    private PropertyListing()
    {
        Id = string.Empty;
        Title = string.Empty;
        Mode = ListingModes.Rent;
        NeighborhoodId = string.Empty;
        Address = string.Empty;
        HeatingType = HeatingTypes.CentralOwn;
        VibeTags = [];
        Images = [];
        Description = string.Empty;
        RedFlags = [];
        OwnerContact = string.Empty;
    }

    public PropertyListing(
        string id,
        string title,
        string mode,
        decimal price,
        int sqm,
        int rooms,
        int floor,
        int totalFloors,
        bool hasElevator,
        int buildYear,
        string neighborhoodId,
        string address,
        double lat,
        double lng,
        string heatingType,
        bool insulated,
        bool petFriendly,
        bool workFromHomeReady,
        int naturalLightScore,
        int cozyScore,
        IReadOnlyList<string> vibeTags,
        IReadOnlyList<string> images,
        string description,
        IReadOnlyList<string> redFlags,
        string ownerContact)
    {
        Validate(
            id,
            title,
            mode,
            price,
            sqm,
            rooms,
            floor,
            totalFloors,
            buildYear,
            neighborhoodId,
            address,
            heatingType,
            naturalLightScore,
            cozyScore,
            vibeTags,
            images,
            description,
            redFlags,
            ownerContact);

        Id = id;
        Title = title;
        Mode = mode;
        Price = price;
        Sqm = sqm;
        Rooms = rooms;
        Floor = floor;
        TotalFloors = totalFloors;
        HasElevator = hasElevator;
        BuildYear = buildYear;
        NeighborhoodId = neighborhoodId;
        Address = address;
        Lat = lat;
        Lng = lng;
        HeatingType = heatingType;
        Insulated = insulated;
        PetFriendly = petFriendly;
        WorkFromHomeReady = workFromHomeReady;
        NaturalLightScore = naturalLightScore;
        CozyScore = cozyScore;
        VibeTags = vibeTags;
        Images = images;
        Description = description;
        RedFlags = redFlags;
        OwnerContact = ownerContact;
    }

    public string Id { get; private set; }

    public string Title { get; private set; }

    public string Mode { get; private set; }

    public decimal Price { get; private set; }

    public int Sqm { get; private set; }

    public int Rooms { get; private set; }

    public int Floor { get; private set; }

    public int TotalFloors { get; private set; }

    public bool HasElevator { get; private set; }

    public int BuildYear { get; private set; }

    public string NeighborhoodId { get; private set; }

    public string Address { get; private set; }

    public double Lat { get; private set; }

    public double Lng { get; private set; }

    public string HeatingType { get; private set; }

    public bool Insulated { get; private set; }

    public bool PetFriendly { get; private set; }

    public bool WorkFromHomeReady { get; private set; }

    public int NaturalLightScore { get; private set; }

    public int CozyScore { get; private set; }

    public IReadOnlyList<string> VibeTags { get; private set; }

    public IReadOnlyList<string> Images { get; private set; }

    public string Description { get; private set; }

    public IReadOnlyList<string> RedFlags { get; private set; }

    public string OwnerContact { get; private set; }

    public Neighborhood? Neighborhood { get; private set; }

    public void UpdateAddress(string address)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        Address = address;
    }

    private static void Validate(
        string id,
        string title,
        string mode,
        decimal price,
        int sqm,
        int rooms,
        int floor,
        int totalFloors,
        int buildYear,
        string neighborhoodId,
        string address,
        string heatingType,
        int naturalLightScore,
        int cozyScore,
        IReadOnlyList<string> vibeTags,
        IReadOnlyList<string> images,
        string description,
        IReadOnlyList<string> redFlags,
        string ownerContact)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(neighborhoodId);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerContact);
        ArgumentNullException.ThrowIfNull(vibeTags);
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(redFlags);

        if (!ListingModes.IsValid(mode))
        {
            throw new ArgumentException("Invalid listing mode.", nameof(mode));
        }

        if (!HeatingTypes.IsValid(heatingType))
        {
            throw new ArgumentException("Invalid heating type.", nameof(heatingType));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sqm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rooms);

        if (floor < 0 || totalFloors < 1 || floor > totalFloors)
        {
            throw new ArgumentOutOfRangeException(nameof(floor));
        }

        if (buildYear is < 1900 or > 2035)
        {
            throw new ArgumentOutOfRangeException(nameof(buildYear));
        }

        if (naturalLightScore is < 1 or > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(naturalLightScore));
        }

        if (cozyScore is < 1 or > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(cozyScore));
        }
    }
}
