using Microsoft.Extensions.Logging.Console;

namespace CozyNest.Api.Observability;

public static class LoggingSetup
{
    private const string HostingRequestCategory = "Microsoft.AspNetCore.Hosting.Diagnostics";

    public static ILoggingBuilder AddApiLogging(this ILoggingBuilder logging)
    {
        ArgumentNullException.ThrowIfNull(logging);

        logging.ClearProviders();
        logging.AddConsole(options => options.FormatterName = JsonLogConsoleFormatter.FormatterName);
        logging.AddConsoleFormatter<JsonLogConsoleFormatter, ConsoleFormatterOptions>();
        logging.AddFilter(HostingRequestCategory, LogLevel.None);

        return logging;
    }
}
