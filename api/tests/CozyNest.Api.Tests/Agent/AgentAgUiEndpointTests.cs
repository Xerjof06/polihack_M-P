using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Agent;

namespace CozyNest.Api.Tests.Agent;

public sealed class AgentAgUiEndpointTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public AgentAgUiEndpointTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostAgUiStreamsRequiredSseEvents()
    {
        var input = new AgUiRunInputDto(
            ThreadId: "test-thread",
            RunId: "test-run",
            State: null,
            Messages: [new AgUiMessageItem("msg-1", "user", JsonSerializer.SerializeToElement("Caută chirie cozy cu 2 camere în Gheorgheni"))],
            Tools: null,
            Context: null,
            ForwardedProps: null);

        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/agent/ag-ui", input);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        string body = await response.Content.ReadAsStringAsync();

        Assert.Contains("\"type\":\"RUN_STARTED\"", body, StringComparison.Ordinal);
        Assert.Contains("\"type\":\"STATE_SNAPSHOT\"", body, StringComparison.Ordinal);
        Assert.Contains("\"type\":\"TEXT_MESSAGE_CONTENT\"", body, StringComparison.Ordinal);
        Assert.Contains("\"type\":\"RUN_FINISHED\"", body, StringComparison.Ordinal);
    }
}
