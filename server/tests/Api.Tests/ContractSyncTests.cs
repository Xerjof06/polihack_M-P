using System.Text.Json;
using Api.Models;
using Xunit;

namespace Api.Tests;

public class ContractSyncTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public void AngularMockResponse_MatchesCSharpContractSchema()
    {
        // Traverse upwards to find repo root and locate sample-response.json
        var currentDir = new DirectoryInfo(AppContext.BaseDirectory);
        string? targetPath = null;

        while (currentDir != null)
        {
            var candidate = Path.Combine(currentDir.FullName, "client", "src", "assets", "mocks", "sample-response.json");
            if (File.Exists(candidate))
            {
                targetPath = candidate;
                break;
            }
            currentDir = currentDir.Parent;
        }

        Assert.NotNull(targetPath);
        Assert.True(File.Exists(targetPath), $"Angular mock file was not found at expected path: {targetPath}");

        var jsonContent = File.ReadAllText(targetPath);
        Assert.False(string.IsNullOrWhiteSpace(jsonContent), "Angular mock file is empty!");

        var parsed = JsonSerializer.Deserialize<AiAnalysisResponse>(jsonContent, JsonOptions);

        Assert.NotNull(parsed);
        Assert.False(string.IsNullOrWhiteSpace(parsed.Summary), "Summary in mock contract cannot be empty");
        Assert.Contains(parsed.RiskOrEfficiencyLevel, new[] { "OPTIMAL", "WARNING", "CRITICAL" });
        Assert.NotEmpty(parsed.RecommendedActions);
        Assert.NotEmpty(parsed.MapPoints);

        foreach (var action in parsed.RecommendedActions)
        {
            Assert.False(string.IsNullOrWhiteSpace(action.Title), "Action item title cannot be empty");
            Assert.False(string.IsNullOrWhiteSpace(action.Description), "Action item description cannot be empty");
            Assert.Contains(action.Priority, new[] { "HIGH", "MEDIUM", "LOW" });
        }

        foreach (var point in parsed.MapPoints)
        {
            Assert.False(string.IsNullOrWhiteSpace(point.Label), "Map point label cannot be empty");
            Assert.InRange(point.Lat, -90.0, 90.0);
            Assert.InRange(point.Lng, -180.0, 180.0);
            Assert.Contains(point.Category, new[] { "START", "STATION", "ALERT", "DESTINATION" });
        }
    }
}
