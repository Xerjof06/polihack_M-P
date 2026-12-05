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

    [Fact]
    public void FairPriceDetectsSeverelyOverpricedPropertyWithExactDeltaAndLowerNegotiationTarget()
    {
        var service = new FairPriceService();
        Neighborhood neighborhood = CreateGheorgheni();
        var overpriced = new PropertyListing(
            "prop-very-over",
            "Apartament supraevaluat 2 camere",
            ListingModes.Rent,
            1050m,
            50,
            2,
            2,
            5,
            true,
            2015,
            "gheorgheni",
            "Str. Test 11",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            8,
            8,
            ["modern"],
            ["/images/properties/prop-cj-01.jpg"],
            "Apartament 2 camere",
            [],
            "Alex");

        FairPriceAnalysisDto analysis = service.Analyze(overpriced, neighborhood);

        decimal expectedFair = Math.Round(11.5m * 50 * (1m + 0.04m + 0.05m + 0.02m + 0.03m + 0.05m + 0.04m), 0);
        decimal expectedDelta = Math.Round(((1050m - expectedFair) / expectedFair) * 100m, 1);

        Assert.Equal(FairPriceVerdicts.Overpriced, analysis.Verdict);
        Assert.Equal(expectedFair, analysis.ExpectedFairPrice);
        Assert.Equal(expectedDelta, analysis.DeltaPercent);
        Assert.True(analysis.DeltaPercent > 15m);
        Assert.Equal(expectedFair, analysis.SuggestedNegotiationTarget);
        Assert.True(analysis.SuggestedNegotiationTarget < overpriced.Price);
    }

    [Fact]
    public void FairPriceReturnsGreatDealAndFairForSolidMarketListings()
    {
        var service = new FairPriceService();
        Neighborhood neighborhood = CreateGheorgheni();

        var greatDeal = new PropertyListing(
            "prop-deal",
            "Apartament 2 camere super preț",
            ListingModes.Rent,
            540m,
            55,
            2,
            2,
            5,
            true,
            2021,
            "gheorgheni",
            "Str. Test 12",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            9,
            9,
            ["cozy", "modern"],
            ["/images/properties/prop-cj-01.jpg"],
            "Apartament luminos",
            [],
            "Mihai");

        var fair = new PropertyListing(
            "prop-fair",
            "Apartament 2 camere preț corect",
            ListingModes.Rent,
            780m,
            55,
            2,
            2,
            5,
            true,
            2021,
            "gheorgheni",
            "Str. Test 13",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            9,
            9,
            ["cozy", "modern"],
            ["/images/properties/prop-cj-01.jpg"],
            "Apartament luminos",
            [],
            "Mihai");

        FairPriceAnalysisDto dealAnalysis = service.Analyze(greatDeal, neighborhood);
        FairPriceAnalysisDto fairAnalysis = service.Analyze(fair, neighborhood);

        Assert.Equal(FairPriceVerdicts.GreatDeal, dealAnalysis.Verdict);
        Assert.True(dealAnalysis.DeltaPercent <= -5m);
        Assert.Equal(greatDeal.Price, dealAnalysis.SuggestedNegotiationTarget);

        Assert.Equal(FairPriceVerdicts.Fair, fairAnalysis.Verdict);
        Assert.InRange(fairAnalysis.DeltaPercent, -5m, 5m);
    }

    [Fact]
    public void FairPriceTrapElectricWalkupWithoutExplicitRedFlagsNeverReturnsGreatDeal()
    {
        var service = new FairPriceService();
        Neighborhood neighborhood = CreateGheorgheni();
        var cheapTrap = new PropertyListing(
            "prop-electric-trap",
            "Chirie suspicios de ieftină",
            ListingModes.Rent,
            290m,
            45,
            2,
            4,
            4,
            false,
            1976,
            "gheorgheni",
            "Str. Test 14",
            46.77,
            23.62,
            HeatingTypes.Electric,
            false,
            false,
            false,
            5,
            4,
            ["budget"],
            ["/images/properties/prop-cj-09.jpg"],
            "Chirie ieftină etaj 4 fără lift",
            [],
            "Dan");

        FairPriceAnalysisDto analysis = service.Analyze(cheapTrap, neighborhood);

        Assert.Equal(FairPriceVerdicts.SuspiciousRedFlags, analysis.Verdict);
        Assert.NotEqual(FairPriceVerdicts.GreatDeal, analysis.Verdict);
        Assert.Contains(analysis.ReasoningFactors, f => f.Contains("fără lift", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(analysis.ReasoningFactors, f => f.Contains("electric", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FairPriceAndTrueCostHandleBuyModeAndNullGuardsCleanly()
    {
        var fairService = new FairPriceService();
        var trueCostService = new TrueCostService();
        Neighborhood neighborhood = CreateGheorgheni();

        var modernBuy = new PropertyListing(
            "prop-buy-modern",
            "Apartament modern 2 camere de vânzare",
            ListingModes.Buy,
            165000m,
            60,
            2,
            3,
            6,
            true,
            2022,
            "gheorgheni",
            "Str. Test 15",
            46.77,
            23.62,
            HeatingTypes.CentralOwn,
            true,
            true,
            true,
            9,
            9,
            ["modern", "scandinavian"],
            ["/images/properties/prop-cj-17.jpg"],
            "Apartament modern",
            [],
            "Irina");

        FairPriceAnalysisDto fairBuy = fairService.Analyze(modernBuy, neighborhood);
        TrueCostBreakdownDto costBuy = trueCostService.Calculate(modernBuy, neighborhood);

        Assert.Equal(2750m, fairBuy.PricePerSqm);
        Assert.Equal(0m, fairBuy.ExpectedFairPrice % 500m);
        Assert.Equal(2750m, costBuy.PricePerSqm);
        Assert.Equal(0m, costBuy.MonthlyRent);
        Assert.Equal(0m, costBuy.EstimatedWinterUtilities);
        Assert.Equal(0m, costBuy.TotalMonthlyRentCost);
        Assert.Equal(0m, costBuy.Deposit);
        Assert.Equal(0m, costBuy.AgencyFee);
        Assert.Equal(0m, costBuy.EstimatedRenovationCost);
        Assert.Equal(modernBuy.Price, costBuy.UpfrontMoveInCost);

        Assert.Throws<ArgumentNullException>(() => fairService.Analyze(null!, neighborhood));
        Assert.Throws<ArgumentNullException>(() => fairService.Analyze(modernBuy, null!));
        Assert.Throws<ArgumentNullException>(() => trueCostService.Calculate(null!, neighborhood));
        Assert.Throws<ArgumentNullException>(() => trueCostService.Calculate(modernBuy, null!));
    }

    [Fact]
    public void TrueCostRentVerifiesDepositAgencyFeeAndUpfrontMoveInMath()
    {
        var trueCostService = new TrueCostService();
        Neighborhood neighborhood = CreateGheorgheni();
        var rent = new PropertyListing(
            "prop-rent-math",
            "Apartament 2 camere",
            ListingModes.Rent,
            650m,
            52,
            2,
            2,
            5,
            true,
            2020,
            "gheorgheni",
            "Str. Test 16",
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
            "Ana");

        TrueCostBreakdownDto cost = trueCostService.Calculate(rent, neighborhood);

        Assert.Equal(650m, cost.MonthlyRent);
        Assert.Equal(650m, cost.Deposit);
        Assert.Equal(325m, cost.AgencyFee);
        Assert.Equal(1625m, cost.UpfrontMoveInCost);
        Assert.Equal(650m + cost.EstimatedWinterUtilities, cost.TotalMonthlyRentCost);
    }
}
