using CozyNest.Domain.RealEstate;

namespace CozyNest.Domain.Tests.RealEstate;

public sealed class DomainEntityTests
{
    [Fact]
    public void NeighborhoodRejectsOutOfRangeScore()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Neighborhood(
            "gheorgheni",
            "Gheorgheni",
            "Cluj-Napoca",
            11.5m,
            2750m,
            11,
            8,
            9,
            []));
    }

    [Fact]
    public void PropertyRejectsInvalidHeatingType()
    {
        Assert.Throws<ArgumentException>(() => new PropertyListing(
            "prop-1",
            "Test",
            ListingModes.Rent,
            500m,
            50,
            2,
            2,
            4,
            true,
            2020,
            "gheorgheni",
            "Str. Test 1",
            46.77,
            23.62,
            "wood",
            true,
            true,
            true,
            8,
            9,
            ["cozy"],
            ["https://example.com/a.jpg"],
            "Apartament luminos",
            [],
            "Owner"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15)]
    public void PropertyRejectsNonPositiveSqm(int invalidSqm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PropertyListing(
            "prop-sqm",
            "Test",
            ListingModes.Rent,
            500m,
            invalidSqm,
            2,
            1,
            4,
            true,
            2020,
            "gheorgheni",
            "Str. Test 1",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            8,
            8,
            ["cozy"],
            ["/images/properties/prop-cj-01.jpg"],
            "Apartament luminos",
            [],
            "Owner"));
    }

    [Fact]
    public void PropertyRejectsInvalidListingModeAndNonPositivePrice()
    {
        Assert.Throws<ArgumentException>(() => new PropertyListing(
            "prop-mode",
            "Test",
            "lease",
            500m,
            50,
            2,
            1,
            4,
            true,
            2020,
            "gheorgheni",
            "Str. Test 1",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            8,
            8,
            ["cozy"],
            ["/images/properties/prop-cj-01.jpg"],
            "Apartament luminos",
            [],
            "Owner"));

        Assert.Throws<ArgumentOutOfRangeException>(() => new PropertyListing(
            "prop-price",
            "Test",
            ListingModes.Rent,
            0m,
            50,
            2,
            1,
            4,
            true,
            2020,
            "gheorgheni",
            "Str. Test 1",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            8,
            8,
            ["cozy"],
            ["/images/properties/prop-cj-01.jpg"],
            "Apartament luminos",
            [],
            "Owner"));
    }
}
