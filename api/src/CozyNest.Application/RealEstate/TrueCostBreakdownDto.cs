namespace CozyNest.Application.RealEstate;

public sealed record TrueCostBreakdownDto(
    string PropertyId,
    string Mode,
    decimal MonthlyRent,
    decimal EstimatedWinterUtilities,
    decimal TotalMonthlyRentCost,
    decimal Deposit,
    decimal AgencyFee,
    decimal UpfrontMoveInCost,
    decimal PricePerSqm,
    decimal EstimatedRenovationCost,
    int DevelopmentPotentialScore,
    string UpcomingProjectsSummary);
