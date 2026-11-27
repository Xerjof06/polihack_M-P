using Bmw.Domain.Diagnostics;

namespace Bmw.Domain.Tests.Diagnostics;

public sealed class CarDataVehicleProfileTests
{
    [Fact]
    public void ConstructorCreatesProfileWhenInvariantsHold()
    {
        var profile = new CarDataVehicleProfile(
            "bmw-x3-g45",
            "WBA55GP090N128491",
            "BMW X3 G45 (2025)",
            "OS 9 (07/2026.20)",
            "RO",
            "EU",
            74,
            false,
            12,
            50,
            "Vodafone NL",
            true,
            "6.5",
            null,
            46.7712,
            23.6236,
            "Cluj-Napoca, RO");

        Assert.Equal("bmw-x3-g45", profile.Id);
        Assert.Equal(50, profile.CarDataQuotaLimit);
    }

    [Theory]
    [InlineData(-1, 12, 50, 46.7, 23.6)]
    [InlineData(1, -1, 50, 46.7, 23.6)]
    [InlineData(1, 0, 0, 46.7, 23.6)]
    [InlineData(1, 0, 50, 91.0, 23.6)]
    [InlineData(1, 0, 50, 46.7, -181.0)]
    public void ConstructorRejectsInvalidNumericInvariants(
        int syncAge,
        int quotaUsed,
        int quotaLimit,
        double lat,
        double lng)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CarDataVehicleProfile(
                "bmw-x3-g45",
                "WBA55GP090N128491",
                "BMW X3 G45 (2025)",
                "OS 9",
                "RO",
                "EU",
                syncAge,
                true,
                quotaUsed,
                quotaLimit,
                null,
                true,
                null,
                null,
                lat,
                lng,
                "Cluj-Napoca, RO"));
    }

    [Fact]
    public void ConstructorRejectsBlankId()
    {
        Assert.Throws<ArgumentException>(() =>
            new CarDataVehicleProfile(
                " ",
                "WBA55GP090N128491",
                "BMW X3 G45 (2025)",
                "OS 9",
                "RO",
                "EU",
                1,
                true,
                1,
                50,
                null,
                true,
                null,
                null,
                46.7,
                23.6,
                "Cluj-Napoca, RO"));
    }
}
