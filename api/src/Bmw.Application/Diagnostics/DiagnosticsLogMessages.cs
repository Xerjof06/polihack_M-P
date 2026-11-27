using Microsoft.Extensions.Logging;

namespace Bmw.Application.Diagnostics;

internal static partial class DiagnosticsLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Running MCP fallback diagnostics for scenario")]
    public static partial void RunningFallbackDiagnostics(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "OpenAI completion returned no result; switching to MCP fallback")]
    public static partial void OpenAiFallbackTriggered(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Diagnostic requested for unknown vehicle profile")]
    public static partial void UnknownVehicleRequested(this ILogger logger);
}
