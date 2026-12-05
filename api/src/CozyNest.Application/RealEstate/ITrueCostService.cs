using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

public interface ITrueCostService
{
    TrueCostBreakdownDto Calculate(PropertyListing listing, Neighborhood neighborhood);
}
