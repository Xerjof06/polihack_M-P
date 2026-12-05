using System.Text.Json.Serialization;

namespace CozyNest.Application.Agent;

public sealed record PreferenceQuestionCardPayload(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("questionId")] string QuestionId,
    [property: JsonPropertyName("question")] string Question,
    [property: JsonPropertyName("options")] IReadOnlyList<PreferenceOptionItem> Options);

