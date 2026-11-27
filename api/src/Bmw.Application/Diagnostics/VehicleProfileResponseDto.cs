namespace Bmw.Application.Diagnostics;

public sealed record VehicleProfileResponseDto(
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
    string LastKnownLocation);
