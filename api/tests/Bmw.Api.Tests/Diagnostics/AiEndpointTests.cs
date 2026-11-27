using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Bmw.Api.Errors;
using Bmw.Api.Tests.Infrastructure;
using Bmw.Application.Diagnostics;

namespace Bmw.Api.Tests.Diagnostics;

public sealed class AiEndpointTests : IClassFixture<ApiTestFactory>
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient _client;

    public AiEndpointTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostAiAnalyzeReturnsFallbackSchemaForValidRequest()
    {
        var request = new AiAnalysisRequestDto
        {
            VehicleId = "bmw-i4-edrive40",
            SymptomInput = "Remote Parking a dispărut după update-ul 03/2026.30",
            ScenarioName = "Remote Parking a dispărut după update-ul 03/2026.30 (i4 eDrive40)",
        };

        using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/ai/analyze", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        AiAnalysisResponseDto? result = await response.Content.ReadFromJsonAsync<AiAnalysisResponseDto>(_jsonOptions);
        Assert.NotNull(result);
        Assert.True(result.IsFallback);
        Assert.False(string.IsNullOrWhiteSpace(result.Summary));
        Assert.False(string.IsNullOrWhiteSpace(result.RiskOrEfficiencyLevel));
        Assert.NotEmpty(result.RecommendedActions);
        Assert.NotEmpty(result.MapPoints);
        Assert.NotEmpty(result.McpToolsExecuted);
        Assert.NotNull(result.GeneratedTicket);
    }

    [Fact]
    public async Task PostAiAnalyzeWithEmptySymptomReturnsProblemDetailsInvalidRequest()
    {
        using var content = new StringContent(
            """{"vehicleId":"bmw-x3-g45","symptomInput":"","scenarioName":"Test"}""",
            Encoding.UTF8,
            "application/json");

        using HttpResponseMessage response = await _client.PostAsync("/api/ai/analyze", content);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(RefusalResults.ContentType, response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(body);
        JsonElement root = doc.RootElement;
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("invalid-request", root.GetProperty("code").GetString());
        Assert.Equal("required", root.GetProperty("errors").GetProperty("symptomInput")[0].GetString());
    }

    [Fact]
    public async Task PostAiAnalyzeWithUnknownVehicleReturns422CodedRefusal()
    {
        var request = new AiAnalysisRequestDto
        {
            VehicleId = "bmw-unknown-999",
            SymptomInput = "Nu merge Remote 3D View",
            ScenarioName = "Test",
        };

        using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/ai/analyze", request);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(RefusalResults.ContentType, response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(body);
        JsonElement root = doc.RootElement;
        Assert.Equal(422, root.GetProperty("status").GetInt32());
        Assert.Equal("vehicle-not-found", root.GetProperty("code").GetString());
    }
}
