namespace Bmw.Application.Errors;

public sealed record FieldError(string Field, ErrorCode Code);
