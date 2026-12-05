using CozyNest.Application.RealEstate;

namespace CozyNest.Application.Agent;

public sealed record AgentToolCallRecord(
    string ToolName,
    string ArgumentsJson,
    string ResultJson);
