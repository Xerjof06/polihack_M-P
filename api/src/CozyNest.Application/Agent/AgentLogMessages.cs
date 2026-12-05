using Microsoft.Extensions.Logging;

namespace CozyNest.Application.Agent;

internal static partial class AgentLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Running deterministic CozyNest AG-UI fallback orchestrator")]
    public static partial void RunningDeterministicFallback(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Hydrated AG-UI shared state for mode {Mode} with {ListingCount} listings and {RejectedCount} rejected ids")]
    public static partial void HydratedSharedState(this ILogger logger, string mode, int listingCount, int rejectedCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Detected narrow filter bottleneck ({InitialCount} results); suggested compromise unlocking {CompromiseCount} options")]
    public static partial void CompromiseSuggested(this ILogger logger, int initialCount, int compromiseCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Emitted HITL viewing interrupt for property {PropertyId}")]
    public static partial void ViewingInterruptEmitted(this ILogger logger, string propertyId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Confirmed and persisted HITL viewing {ViewingId} for property {PropertyId}")]
    public static partial void ViewingConfirmedViaHitl(this ILogger logger, Guid viewingId, string propertyId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cancelled pending HITL viewing draft for property {PropertyId}")]
    public static partial void ViewingCancelledViaHitl(this ILogger logger, string propertyId);
}
