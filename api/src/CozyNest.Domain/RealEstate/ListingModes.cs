namespace CozyNest.Domain.RealEstate;

public static class ListingModes
{
    public const string Rent = "rent";

    public const string Buy = "buy";

    public static bool IsValid(string? mode) =>
        string.Equals(mode, Rent, StringComparison.Ordinal)
        || string.Equals(mode, Buy, StringComparison.Ordinal);
}
