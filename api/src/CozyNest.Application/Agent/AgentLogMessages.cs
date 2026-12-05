using Microsoft.Extensions.Logging;

namespace CozyNest.Application.Agent;

internal static partial class AgentLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Running deterministic CozyNest AG-UI fallback orchestrator")]
    public static partial void RunningDeterministicFallback(this ILogger logger);
}
