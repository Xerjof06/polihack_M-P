using CozyNest.Application.RealEstate;

namespace CozyNest.Application.Agent;

public sealed record AgentTurnResult(
    string AssistantReply,
    AgUiSharedStateItem UpdatedState,
    IReadOnlyList<AgentToolCallRecord> ExecutedBackendTools,
    IReadOnlyList<object> A2UiPayloads,
    AgentToolCallRecord? FrontendActionToTrigger,
    ViewingBookingDraftItem? InterruptDraft = null);
