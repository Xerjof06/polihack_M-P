using System.Text.Json;

using CozyNest.Application.Agent;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AgentController(ICozyNestAgentOrchestrator orchestrator) : ControllerBase
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    [HttpPost("ag-ui")]
    public async Task RunAgUi(
        [FromBody] AgUiRunInputDto input,
        CancellationToken cancellationToken)
    {
        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        await foreach (AgUiStreamEvent streamEvent in orchestrator.RunAsync(input, cancellationToken))
        {
            string payload = JsonSerializer.Serialize(streamEvent, _jsonOptions);
            await Response.WriteAsync($"data: {payload}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
}
