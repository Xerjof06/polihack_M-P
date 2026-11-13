using System.Text.Json;

namespace Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", () => Results.Content(
            JsonSerializer.Serialize(new
            {
                status = "Healthy",
                service = "BMW TechWorks PoliHack API",
                timestamp = DateTime.UtcNow
            }),
            "application/json"
        ))
        .WithName("HealthCheck")
        .WithOpenApi();
    }
}
