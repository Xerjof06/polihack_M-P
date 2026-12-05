using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.Tests.RealEstate;

public sealed class FairPriceAndTrueCostTests
{
    private static Neighborhood CreateGheorgheni() =>
        new(
            "gheorgheni",
            "Gheorgheni",
            "Cluj-Napoca",
            11.5m,
            2750m,
            8,
            8,
            9,
            ["Extindere Iulius Parc", "Parcul Est"]);

    [Fact]
    public void FairPriceDetectsSlightlyOverpricedPropertyWithNegotiationTarget()
    {
        var service = new FairPriceService();
        Neighborhood neighborhood = CreateGheorgheni();
        var property = new PropertyListing(
            "prop-over",
            "Apartament 2 camere negociabil",
            ListingModes.Rent,
            860m,
            55,
            2,
            2,
            5,
            true,
            2020,
            "gheorgheni",
            "Str. Unirii 19",
            46.76,
            23.63,
            HeatingTypes.CentralOwn,
            true,
            false,
            true,
            9,
            8,
            ["cozy", "modern"],
            ["https://example.com/1.jpg"],
            "Apartament modern",
            [],
            "Vlad");

        FairPriceAnalysisDto analysis = service.Analyze(property, neighborhood);

        Assert.Equal(FairPriceVerdicts.SlightlyOverpriced, analysis.Verdict);
        Assert.True(analysis.DeltaPercent > 5m);
        Assert.True(analysis.SuggestedNegotiationTarget < property.Price);
        Assert.NotEmpty(analysis.ReasoningFactors);
    }

    [Fact]
    public void FairPriceFlagsTrapListingAsSuspiciousRedFlags()
    {
        var service = new FairPriceService();
        Neighborhood neighborhood = CreateGheorgheni();
        var trap = new PropertyListing(
            "prop-trap",
            "Garsonieră ieftină etaj 4 fără lift",
            ListingModes.Rent,
            370m,
            34,
            1,
            4,
            4,
            false,
            1978,
            "gheorgheni",
            "Str. Test 4",
            46.76,
            23.63,
            HeatingTypes.Electric,
            false,
            false,
            false,
            5,
            4,
            ["budget"],
            ["https://example.com/2.jpg"],
            "Fără lift și izolație",
            ["Etaj 4/4 fără lift", "Încălzire electrică costisitoare"],
            "Ioan");

        FairPriceAnalysisDto analysis = service.Analyze(trap, neighborhood);

        Assert.Equal(FairPriceVerdicts.SuspiciousRedFlags, analysis.Verdict);
    }

    [Fact]
    public void TrueCostComputesHigherWinterUtilitiesForUninsulatedElectricThanInsulatedCentral()
    {
        var service = new TrueCostService();
        Neighborhood neighborhood = CreateGheorgheni();

        var cozy = new PropertyListing(
            "prop-cozy",
            "Cozy",
            ListingModes.Rent,
            600m,
            50,
            2,
            2,
            5,
            true,
            2021,
            "gheorgheni",
            "Str. A",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            9,
            9,
            ["cozy"],
            ["https://example.com/a.jpg"],
            "Cozy",
            [],
            "Ana");

        var trap = new PropertyListing(
            "prop-electric",
            "Trap",
            ListingModes.Rent,
            420m,
            50,
            2,
            4,
            4,
            false,
            1978,
            "gheorgheni",
            "Str. B",
            46.77,
            23.62,
            HeatingTypes.Electric,
            false,
            false,
            false,
            5,
            4,
            ["budget"],
            ["https://example.com/b.jpg"],
            "Trap",
            ["Etaj 4 fără lift", "Electric"],
            "Ion");

        TrueCostBreakdownDto cozyCost = service.Calculate(cozy, neighborhood);
        TrueCostBreakdownDto trapCost = service.Calculate(trap, neighborhood);

        Assert.True(trapCost.EstimatedWinterUtilities > cozyCost.EstimatedWinterUtilities);
        Assert.Equal(cozy.Price + cozyCost.EstimatedWinterUtilities, cozyCost.TotalMonthlyRentCost);
        Assert.Equal(cozy.Price, cozyCost.Deposit);
    }

    [Fact]
    public void TrueCostComputesRenovationEstimateForOutdatedBuyListing()
    {
        var service = new TrueCostService();
        Neighborhood neighborhood = CreateGheorgheni();

        var outdatedBuy = new PropertyListing(
            "prop-buy-old",
            "Vechi",
            ListingModes.Buy,
            110000m,
            50,
            2,
            2,
            4,
            false,
            1975,
            "gheorgheni",
            "Str. C",
            46.77,
            23.62,
            HeatingTypes.District,
            false,
            true,
            false,
            5,
            3,
            ["outdated-furniture"],
            ["https://example.com/c.jpg"],
            "Vechi",
            ["Necesită renovare"],
            "Maria");

        TrueCostBreakdownDto buyCost = service.Calculate(outdatedBuy, neighborhood);

        Assert.Equal(17500m, buyCost.EstimatedRenovationCost);
        Assert.Equal(127500m, buyCost.UpfrontMoveInCost);
        Assert.Equal(neighborhood.DevelopmentPotentialScore, buyCost.DevelopmentPotentialScore);
    }

    [Fact]
    public void FairPriceDoesNotPenalizeSingleStoryHouseAsGroundFloorApartment()
    {
        var service = new FairPriceService();
        Neighborhood neighborhood = CreateGheorgheni();
        var house = new PropertyListing(
            "prop-house",
            "Casă 4 camere cu grădină",
            ListingModes.Buy,
            265000m,
            138,
            4,
            0,
            1,
            false,
            2022,
            "gheorgheni",
            "Str. Făgetului 10",
            46.74,
            23.59,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            9,
            9,
            ["cozy", "modern"],
            ["/images/properties/prop-cj-34.jpg"],
            "Casă luminoasă cu curte",
            [],
            "Elena");

        FairPriceAnalysisDto analysis = service.Analyze(house, neighborhood);

        Assert.DoesNotContain(analysis.ReasoningFactors, f => f.Contains("parter", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FairPriceFlagsHighUninsulatedWalkupWithoutExplicitRedFlagsAndAvoidsEmptyParentheses()
    {
        var service = new FairPriceService();
        Neighborhood neighborhood = CreateGheorgheni();
        var structuralTrap = new PropertyListing(
            "prop-walkup-district",
            "Apartament etaj 4 fără lift",
            ListingModes.Rent,
            410m,
            46,
            2,
            4,
            4,
            false,
            1974,
            "gheorgheni",
            "Str. Test 8",
            46.77,
            23.62,
            HeatingTypes.District,
            false,
            false,
            false,
            6,
            5,
            ["budget"],
            ["/images/properties/prop-cj-04.jpg"],
            "Fără lift și izolație",
            [],
            "Radu");

        FairPriceAnalysisDto analysis = service.Analyze(structuralTrap, neighborhood);

        Assert.Equal(FairPriceVerdicts.SuspiciousRedFlags, analysis.Verdict);
        Assert.DoesNotContain("()", analysis.NegotiationArgument, StringComparison.Ordinal);
    }
}
