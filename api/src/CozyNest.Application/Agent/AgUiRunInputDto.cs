using System.Text.Json;

namespace CozyNest.Application.Agent;

public sealed record AgUiRunInputDto(
    string? ThreadId,
    string? RunId,
    JsonElement? State,
    IReadOnlyList<AgUiMessageItem>? Messages,
    IReadOnlyList<AgUiToolItem>? Tools,
    JsonElement? Context,
    JsonElement? ForwardedProps);
