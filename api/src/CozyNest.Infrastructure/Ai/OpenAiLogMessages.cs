using Microsoft.Extensions.Logging;

namespace CozyNest.Infrastructure.Ai;

internal static partial class OpenAiLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "OpenAI API key is absent or placeholder; using deterministic CozyNest fallback")]
    public static partial void MissingOpenAiKey(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "OpenAI completion failed; falling back to deterministic CozyNest orchestrator")]
    public static partial void OpenAiCompletionFailed(this ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipped malformed or unsupported inspiration image payload")]
    public static partial void InvalidInspirationImageSkipped(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Lead qualification API key absent; using deterministic lead qualifier")]
    public static partial void MissingLeadQualificationKey(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lead qualification LLM call failed; falling back to deterministic qualifier")]
    public static partial void LeadQualificationFailed(this ILogger logger, Exception exception);
}
