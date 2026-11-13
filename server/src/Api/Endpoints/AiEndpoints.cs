using System.Text.Json;
using Api.Models;
using Api.Services;

namespace Api.Endpoints;

public static class AiEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static void MapAiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ai").WithTags("AI Orchestrator");

        group.MapPost("/analyze", async (AiAnalysisRequest request, IAiService aiService, CancellationToken ct) =>
        {
            var result = await aiService.AnalyzeScenarioAsync(request, ct);
            return Results.Content(JsonSerializer.Serialize(result, JsonOptions), "application/json");
        })
        .WithName("AnalyzeScenario")
        .WithOpenApi();
    }
}
