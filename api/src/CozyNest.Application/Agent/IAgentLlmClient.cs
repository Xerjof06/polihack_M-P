namespace CozyNest.Application.Agent;

public interface IAgentLlmClient
{
    Task<AgentTurnResult?> CompleteTurnAsync(
        string userPrompt,
        string? inspirationImageDataUrl,
        AgUiSharedStateItem currentState,
        ICozyNestAgentTools tools,
        CancellationToken cancellationToken = default);
}
