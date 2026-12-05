using System.Buffers;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace CozyNest.Api.Observability;

/// <summary>
/// Writes one JSON object per line with a closed list of fields. Nothing else in the state, the scopes or the
/// exception reaches the line, so sensitive data and exception messages cannot leak into logs.
/// </summary>
public sealed class JsonLogConsoleFormatter : ConsoleFormatter
{
    public const string FormatterName = "cozynest-json";

    private const string RenderedCategoryPrefix = "CozyNest.";
    private const string HostLifetimeCategory = "Microsoft.Hosting.Lifetime";
    private const string OriginalFormatKey = "{OriginalFormat}";
    private const string WithheldMessage = "(message withheld)";
    private const string RequestCompletedCategory = "CozyNest.Api.Observability." + nameof(RequestCorrelationMiddleware);
    private const string RequestCompletedEvent = "RequestCompleted";
    private const int MaxInnerExceptionLevels = 8;

    private static readonly JsonWriterOptions _writerOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public JsonLogConsoleFormatter()
        : base(FormatterName)
    {
    }

    public override void Write<TState>(in LogEntry<TState> logEntry, IExternalScopeProvider? scopeProvider, TextWriter textWriter)
    {
        ArgumentNullException.ThrowIfNull(textWriter);

        var state = logEntry.State as IEnumerable<KeyValuePair<string, object?>>;
        var buffer = new ArrayBufferWriter<byte>();

        using (var writer = new Utf8JsonWriter(buffer, _writerOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("timestamp", DateTime.UtcNow.ToString("O"));
            writer.WriteString("level", logEntry.LogLevel.ToString());
            writer.WriteString("category", logEntry.Category);
            writer.WriteString("message", BuildMessage(logEntry, state));
            WriteCorrelationId(writer, scopeProvider);
            WriteException(writer, logEntry.Exception);
            WriteRequestCompletedFields(writer, logEntry.Category, logEntry.EventId, state);
            writer.WriteEndObject();
        }

        textWriter.WriteLine(Encoding.UTF8.GetString(buffer.WrittenSpan));
    }

    private static string BuildMessage<TState>(in LogEntry<TState> logEntry, IEnumerable<KeyValuePair<string, object?>>? state)
    {
        if (logEntry.Category.StartsWith(RenderedCategoryPrefix, StringComparison.Ordinal)
            || logEntry.Category == HostLifetimeCategory)
        {
            return logEntry.Formatter(logEntry.State, null);
        }

        return state?.FirstOrDefault(pair => pair.Key == OriginalFormatKey).Value as string ?? WithheldMessage;
    }

    private static void WriteCorrelationId(Utf8JsonWriter writer, IExternalScopeProvider? scopeProvider)
    {
        string? correlationId = null;
        scopeProvider?.ForEachScope((scope, _) => correlationId = ReadCorrelationId(scope) ?? correlationId, 0);

        if (correlationId is not null)
        {
            writer.WriteString("correlationId", correlationId);
        }
    }

    private static string? ReadCorrelationId(object? scope) =>
        scope is IEnumerable<KeyValuePair<string, object?>> pairs
            ? pairs.FirstOrDefault(pair => pair.Key == ObservabilityFields.CorrelationIdScopeKey).Value as string
            : null;

    private static void WriteException(Utf8JsonWriter writer, Exception? exception)
    {
        if (exception is not null)
        {
            WriteExceptionObject(writer, "exception", exception, MaxInnerExceptionLevels);
        }
    }

    private static void WriteExceptionObject(Utf8JsonWriter writer, string propertyName, Exception exception, int innerLevelsLeft)
    {
        writer.WriteStartObject(propertyName);
        writer.WriteString("type", exception.GetType().FullName);
        WriteFrames(writer, exception);

        if (exception.InnerException is not null && innerLevelsLeft > 0)
        {
            WriteExceptionObject(writer, "inner", exception.InnerException, innerLevelsLeft - 1);
        }

        writer.WriteEndObject();
    }

    private static void WriteFrames(Utf8JsonWriter writer, Exception exception)
    {
        string[] frames = new StackTrace(exception, false).ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        writer.WriteStartArray("frames");

        foreach (string frame in frames)
        {
            writer.WriteStringValue(frame);
        }

        writer.WriteEndArray();
    }

    private static void WriteRequestCompletedFields(
        Utf8JsonWriter writer,
        string category,
        EventId eventId,
        IEnumerable<KeyValuePair<string, object?>>? state)
    {
        if (category != RequestCompletedCategory || eventId.Name != RequestCompletedEvent || state is null)
        {
            return;
        }

        foreach (KeyValuePair<string, object?> pair in state)
        {
            WriteRequestCompletedField(writer, pair.Key, pair.Value);
        }
    }

    private static void WriteRequestCompletedField(Utf8JsonWriter writer, string key, object? value)
    {
        switch (key, value)
        {
            case ("Method", string method):
                writer.WriteString("method", method);
                break;
            case ("Route", string route):
                writer.WriteString("route", route);
                break;
            case ("StatusCode", int statusCode):
                writer.WriteNumber("statusCode", statusCode);
                break;
            case ("DurationMs", long durationMs):
                writer.WriteNumber("durationMs", durationMs);
                break;
        }
    }
}
