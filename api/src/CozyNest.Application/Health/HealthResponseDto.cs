namespace CozyNest.Application.Health;

public sealed record HealthResponseDto(
    string Status,
    string Service,
    HealthChecksItem Checks,
    DateTime Timestamp);
