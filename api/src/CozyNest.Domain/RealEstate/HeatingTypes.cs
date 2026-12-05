namespace CozyNest.Domain.RealEstate;

public static class HeatingTypes
{
    public const string CentralOwn = "central_own";

    public const string District = "district";

    public const string Electric = "electric";

    public static bool IsValid(string? heatingType) =>
        string.Equals(heatingType, CentralOwn, StringComparison.Ordinal)
        || string.Equals(heatingType, District, StringComparison.Ordinal)
        || string.Equals(heatingType, Electric, StringComparison.Ordinal);
}
