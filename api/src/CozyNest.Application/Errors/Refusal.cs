namespace CozyNest.Application.Errors;

public sealed record Refusal(ErrorCode Code, IReadOnlyList<FieldError> Fields)
{
    public Refusal(ErrorCode code)
        : this(code, [])
    {
    }
}
