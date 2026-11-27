using Bmw.Domain.Diagnostics;

namespace Bmw.Application.Diagnostics;

public interface ICarDataDatasetProvider
{
    IReadOnlyList<CarDataVehicleProfile> GetVehicles();
}
