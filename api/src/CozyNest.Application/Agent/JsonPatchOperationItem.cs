using System.Text.Json.Serialization;

namespace CozyNest.Application.Agent;

public sealed record JsonPatchOperationItem(
    [property: JsonPropertyName("op")] string Op,
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("value"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Value = null);

