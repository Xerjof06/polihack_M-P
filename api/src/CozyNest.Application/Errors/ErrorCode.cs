namespace CozyNest.Application.Errors;

/// <summary>
/// A machine code of a refusal, and the closed set of shipped codes.
/// </summary>
public sealed class ErrorCode
{
    public static readonly ErrorCode InvalidRequest = new("invalid-request");

    public static readonly ErrorCode UnreadableBody = new("unreadable-body");

    public static readonly ErrorCode Required = new("required");

    public static readonly ErrorCode TooLong = new("too-long");

    public static readonly ErrorCode TooShort = new("too-short");

    public static readonly ErrorCode InvalidValue = new("invalid-value");

    public static readonly ErrorCode PropertyNotFound = new("property-not-found");

    public static readonly ErrorCode NeighborhoodNotFound = new("neighborhood-not-found");

    public static readonly ErrorCode InvalidComparisonCount = new("invalid-comparison-count");

    public static readonly ErrorCode LeadNotFound = new("lead-not-found");

    public static readonly ErrorCode ContactRequired = new("contact-required");

    public static readonly ErrorCode ConsentRequired = new("consent-required");

    public static readonly ErrorCode InvalidLeadStatus = new("invalid-lead-status");

    private ErrorCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;
}
