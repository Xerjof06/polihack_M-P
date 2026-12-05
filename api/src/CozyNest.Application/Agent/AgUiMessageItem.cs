using System.Text.Json;

namespace CozyNest.Application.Agent;

public sealed record AgUiMessageItem(
    string? Id,
    string? Role,
    JsonElement? Content,
    string? Name = null,
    string? ToolCallId = null);
