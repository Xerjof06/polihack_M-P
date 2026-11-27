using Microsoft.Extensions.Logging;

namespace Bmw.Infrastructure.Ai;

internal static partial class OpenAiLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "OpenAI API key is not configured; using MCP deterministic fallback")]
    public static partial void MissingOpenAiKey(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "OpenAI completion failed; switching to MCP deterministic fallback")]
    public static partial void OpenAiCompletionFailed(this ILogger logger, Exception exception);
}
