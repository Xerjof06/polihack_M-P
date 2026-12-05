using System.Text.Json;

namespace CozyNest.Application.Agent;

public sealed record AgUiToolItem(
    string Name,
    string? Description,
    JsonElement? Parameters);
