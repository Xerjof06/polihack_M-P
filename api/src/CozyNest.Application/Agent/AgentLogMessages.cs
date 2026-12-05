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
}
