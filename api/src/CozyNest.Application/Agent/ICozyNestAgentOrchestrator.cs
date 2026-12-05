namespace CozyNest.Application.Agent;

public interface ICozyNestAgentOrchestrator
{
    IAsyncEnumerable<AgUiStreamEvent> RunAsync(
        AgUiRunInputDto input,
        CancellationToken cancellationToken = default);
}
