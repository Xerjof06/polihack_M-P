using System.Diagnostics;

using Microsoft.AspNetCore.Diagnostics;

namespace CozyNest.Api.Observability;

public sealed partial class RequestCorrelationMiddleware(RequestDelegate next, ILogger<RequestCorrelationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string correlationId = Guid.NewGuid().ToString("N");
        AddResponseHeader(context.Response, correlationId);

        using IDisposable? scope = logger.BeginScope(
            new Dictionary<string, object?> { [ObservabilityFields.CorrelationIdScopeKey] = correlationId });
        long startedAt = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            string method = ToLoggedMethod(context.Request.Method);
            string route = ToLoggedRoute(context);
            long durationMs = (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            RequestCompleted(logger, method, route, context.Response.StatusCode, durationMs);
        }
    }

    private static void AddResponseHeader(HttpResponse response, string correlationId) =>
        response.OnStarting(() =>
        {
            response.Headers[ObservabilityFields.CorrelationIdHeader] = correlationId;

            return Task.CompletedTask;
        });

    private static string ToLoggedMethod(string method) =>
        method is "GET" or "HEAD" or "POST" or "PUT" or "PATCH" or "DELETE" or "OPTIONS" or "TRACE" or "CONNECT"
            ? method
            : ObservabilityFields.OtherMethod;

    private static string ToLoggedRoute(HttpContext context)
    {
        Endpoint? endpoint = context.Features.Get<IExceptionHandlerFeature>()?.Endpoint ?? context.GetEndpoint();

        return (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? ObservabilityFields.UnmatchedRoute;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Request completed {Method} {Route} {StatusCode} in {DurationMs} ms")]
    private static partial void RequestCompleted(ILogger logger, string method, string route, int statusCode, long durationMs);
}
