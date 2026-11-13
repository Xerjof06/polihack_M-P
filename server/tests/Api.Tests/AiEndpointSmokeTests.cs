using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Api.Tests;

public class AiEndpointSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AiEndpointSmokeTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostAiAnalyze_ReturnsSuccessAndValidSchema()
    {
        // Arrange
        var request = new AiAnalysisRequest(
            ScenarioName: "Cluj-Sibiu Route Optimization",
            UserInput: "Optimize charging stops with current battery at 38%",
            TelemetryContext: new Dictionary<string, object>
            {
                { "batteryPercent", 38 },
                { "vehicleModel", "BMW i4 eDrive40" }
            }
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/ai/analyze", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<AiAnalysisResponse>(JsonOptions);
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Summary));
        Assert.False(string.IsNullOrWhiteSpace(result.RiskOrEfficiencyLevel));
        Assert.NotEmpty(result.RecommendedActions);
        Assert.NotEmpty(result.MapPoints);

        // In test mode (no real OpenAI key configured), Fallback response MUST be returned cleanly
        Assert.True(result.IsFallback);
    }
}
