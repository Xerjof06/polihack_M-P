using Bmw.Application.Diagnostics;
using Bmw.Domain.Diagnostics;

namespace Bmw.Infrastructure.Datasets;

internal sealed class JsonCarDataDatasetProvider : ICarDataDatasetProvider
{
    private readonly IReadOnlyList<CarDataVehicleProfile> _vehicles;

    public JsonCarDataDatasetProvider()
    {
        List<CarDataVehicleRecord>? loaded = JsonDatasetLoader.Load<List<CarDataVehicleRecord>>("cardata-telemetry.json");
        _vehicles = loaded is { Count: > 0 }
            ? [.. loaded.Select(ToDomain)]
            : GetDefaultVehicles();
    }

    public IReadOnlyList<CarDataVehicleProfile> GetVehicles() => _vehicles;

    private static CarDataVehicleProfile ToDomain(CarDataVehicleRecord record) =>
        new(
            record.Id,
            record.VinMasked,
            record.Model,
            record.OsVersion,
            record.Country,
            record.OriginMarket,
            record.LastSyncHoursAgo,
            record.IDriveDataPrivacyAllServices,
            record.CarDataQuotaUsed,
            record.CarDataQuotaLimit,
            record.ESimProvider,
            record.RoamingActiveInEu,
            record.AppVersion,
            record.PendingOtaGhost,
            record.LastKnownLat,
            record.LastKnownLng,
            record.LastKnownLocation);

    private static IReadOnlyList<CarDataVehicleProfile> GetDefaultVehicles() =>
    [
        new CarDataVehicleProfile(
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
            "Cluj-Napoca, RO"),
        new CarDataVehicleProfile(
            "bmw-i4-edrive40",
            "WBY73AW050FP84920",
            "BMW i4 eDrive40 (2025)",
            "OS 8.5 (03/2026.30)",
            "DE",
            "EU",
            1,
            true,
            8,
            50,
            "Deutsche Telekom",
            true,
            "6.4",
            "11/2025.50",
            48.1770,
            11.5560,
            "München (BMW Welt), DE"),
        new CarDataVehicleProfile(
            "bmw-x5-g05-us",
            "5UXCR6C08R9U40112",
            "BMW X5 G05 Import SUA (2024)",
            "OS 8.5",
            "RO",
            "US",
            420,
            true,
            3,
            50,
            "AT&T US Telematics",
            false,
            "6.5",
            null,
            44.4268,
            26.1025,
            "București, RO"),
    ];

    private sealed record CarDataVehicleRecord(
        string Id,
        string VinMasked,
        string Model,
        string OsVersion,
        string Country,
        string OriginMarket,
        int LastSyncHoursAgo,
        bool IDriveDataPrivacyAllServices,
        int CarDataQuotaUsed,
        int CarDataQuotaLimit,
        string? ESimProvider,
        bool RoamingActiveInEu,
        string? AppVersion,
        string? PendingOtaGhost,
        double LastKnownLat,
        double LastKnownLng,
        string LastKnownLocation);
}
