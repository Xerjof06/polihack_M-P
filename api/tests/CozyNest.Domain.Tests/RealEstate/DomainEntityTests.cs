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

    [Fact]
    public void ViewingRequestCanConfirmAndCancel()
    {
        var viewing = new ViewingRequest(
            Guid.NewGuid(),
            "prop-cj-01",
            "user-1",
            DateTimeOffset.UtcNow.AddDays(1),
            600m,
            "Doresc o vizionare mâine.",
            ViewingStatuses.PendingApproval,
            DateTimeOffset.UtcNow);

        viewing.Confirm();
        Assert.Equal(ViewingStatuses.Confirmed, viewing.Status);

        viewing.Cancel();
        Assert.Equal(ViewingStatuses.Cancelled, viewing.Status);
    }
}
