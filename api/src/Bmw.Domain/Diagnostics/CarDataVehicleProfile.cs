namespace Bmw.Domain.Diagnostics;

public sealed class CarDataVehicleProfile
{
    public string Id { get; private set; }

    public string VinMasked { get; private set; }

    public string Model { get; private set; }

    public string OsVersion { get; private set; }

    public string Country { get; private set; }

    public string OriginMarket { get; private set; }

    public int LastSyncHoursAgo { get; private set; }

    public bool IDriveDataPrivacyAllServices { get; private set; }

    public int CarDataQuotaUsed { get; private set; }

    public int CarDataQuotaLimit { get; private set; }

    public string? ESimProvider { get; private set; }

    public bool RoamingActiveInEu { get; private set; }

    public string? AppVersion { get; private set; }

    public string? PendingOtaGhost { get; private set; }

    public double LastKnownLat { get; private set; }

    public double LastKnownLng { get; private set; }

    public string LastKnownLocation { get; private set; }

    public CarDataVehicleProfile(
        string id,
        string vinMasked,
        string model,
        string osVersion,
        string country,
        string originMarket,
        int lastSyncHoursAgo,
        bool iDriveDataPrivacyAllServices,
        int carDataQuotaUsed,
        int carDataQuotaLimit,
        string? eSimProvider,
        bool roamingActiveInEu,
        string? appVersion,
        string? pendingOtaGhost,
        double lastKnownLat,
        double lastKnownLng,
        string lastKnownLocation)
    {
        Validate(
            id,
            vinMasked,
            model,
            osVersion,
            country,
            originMarket,
            lastSyncHoursAgo,
            carDataQuotaUsed,
            carDataQuotaLimit,
            lastKnownLat,
            lastKnownLng,
            lastKnownLocation);

        Id = id;
        VinMasked = vinMasked;
        Model = model;
        OsVersion = osVersion;
        Country = country;
        OriginMarket = originMarket;
        LastSyncHoursAgo = lastSyncHoursAgo;
        IDriveDataPrivacyAllServices = iDriveDataPrivacyAllServices;
        CarDataQuotaUsed = carDataQuotaUsed;
        CarDataQuotaLimit = carDataQuotaLimit;
        ESimProvider = eSimProvider;
        RoamingActiveInEu = roamingActiveInEu;
        AppVersion = appVersion;
        PendingOtaGhost = pendingOtaGhost;
        LastKnownLat = lastKnownLat;
        LastKnownLng = lastKnownLng;
        LastKnownLocation = lastKnownLocation;
    }

    private static void Validate(
        string id,
        string vinMasked,
        string model,
        string osVersion,
        string country,
        string originMarket,
        int lastSyncHoursAgo,
        int carDataQuotaUsed,
        int carDataQuotaLimit,
        double lastKnownLat,
        double lastKnownLng,
        string lastKnownLocation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(vinMasked);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(osVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(country);
        ArgumentException.ThrowIfNullOrWhiteSpace(originMarket);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastKnownLocation);
        ArgumentOutOfRangeException.ThrowIfNegative(lastSyncHoursAgo);
        ArgumentOutOfRangeException.ThrowIfNegative(carDataQuotaUsed);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(carDataQuotaLimit);
        ArgumentOutOfRangeException.ThrowIfLessThan(lastKnownLat, -90.0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lastKnownLat, 90.0);
        ArgumentOutOfRangeException.ThrowIfLessThan(lastKnownLng, -180.0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lastKnownLng, 180.0);
    }
}
