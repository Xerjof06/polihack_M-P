namespace Bmw.Domain.Diagnostics;

public sealed record RegionalBackendStatus(
    string Country,
    string OriginMarket,
    string ConnectedDriveServerStatus,
    string ESimRoamingStatus,
    string RemoteCommandLatency,
    string DiagnosticNote);
