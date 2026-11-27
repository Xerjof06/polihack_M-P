using System.Text.Json;

using Bmw.Api.Tests.Infrastructure;
using Bmw.Application.Diagnostics;

namespace Bmw.Api.Tests.Diagnostics;

public sealed class ContractSyncTests
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly string[] _riskLevels = ["OPTIMAL", "WARNING", "CRITICAL"];
    private static readonly string[] _actionPriorities = ["HIGH", "MEDIUM", "LOW"];
    private static readonly string[] _mapCategories = ["START", "STATION", "ALERT", "DESTINATION"];

    [Fact]
    public void AngularMockResponseMatchesCSharpContractSchema()
    {
        string targetPath = Path.Combine(
            ApiTestHost.FindRepositoryRoot(),
            "web",
            "public",
            "mocks",
            "sample-response.json");

        Assert.True(File.Exists(targetPath), $"Web mock file was not found at expected path: {targetPath}");

        string jsonContent = File.ReadAllText(targetPath);
        Assert.False(string.IsNullOrWhiteSpace(jsonContent));

        AiAnalysisResponseDto? parsed = JsonSerializer.Deserialize<AiAnalysisResponseDto>(jsonContent, _jsonOptions);

        Assert.NotNull(parsed);
        Assert.False(string.IsNullOrWhiteSpace(parsed.Summary));
        Assert.Contains(parsed.RiskOrEfficiencyLevel, _riskLevels);
        Assert.NotEmpty(parsed.RecommendedActions);
        Assert.NotEmpty(parsed.MapPoints);
        Assert.NotEmpty(parsed.McpToolsExecuted);
        Assert.NotNull(parsed.GeneratedTicket);

        foreach (AiActionItem action in parsed.RecommendedActions)
        {
            Assert.False(string.IsNullOrWhiteSpace(action.Title));
            Assert.False(string.IsNullOrWhiteSpace(action.Description));
            Assert.Contains(action.Priority, _actionPriorities);
        }

        foreach (MapPointItem point in parsed.MapPoints)
        {
            Assert.False(string.IsNullOrWhiteSpace(point.Label));
            Assert.InRange(point.Lat, -90.0, 90.0);
            Assert.InRange(point.Lng, -180.0, 180.0);
            Assert.Contains(point.Category, _mapCategories);
        }

        foreach (McpToolCallItem tool in parsed.McpToolsExecuted)
        {
            Assert.False(string.IsNullOrWhiteSpace(tool.ToolName));
            Assert.False(string.IsNullOrWhiteSpace(tool.ResultSummary));
        }

        Assert.False(string.IsNullOrWhiteSpace(parsed.GeneratedTicket.TicketId));
        Assert.False(string.IsNullOrWhiteSpace(parsed.GeneratedTicket.RootCauseCategory));
    }
}
