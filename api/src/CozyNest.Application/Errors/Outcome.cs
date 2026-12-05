namespace CozyNest.Application.Errors;

/// <summary>
/// Holds the value or the refusal, never both. A service returns it instead of throwing for an expected refusal.
/// </summary>
public sealed class Outcome<T>
{
    private readonly T _value;

    public Outcome(T value)
    {
        _value = value;
    }

    public Outcome(Refusal refusal)
    {
        ArgumentNullException.ThrowIfNull(refusal);
        _value = default!;
        Refusal = refusal;
    }

    public Refusal? Refusal { get; }

    public T Value
    {
        get
        {
            if (Refusal is not null)
            {
                throw new InvalidOperationException("A refused outcome has no value.");
            }

            return _value;
        }
    }
}
