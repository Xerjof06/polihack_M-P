using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

public interface IFairPriceService
{
    FairPriceAnalysisDto Analyze(PropertyListing listing, Neighborhood neighborhood);
}
