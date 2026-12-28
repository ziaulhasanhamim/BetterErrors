namespace BetterErrors;

/// <summary>
/// Zero-size token representing a successful void <see cref="Result"/>.
/// </summary>
public readonly record struct Unit
{
    /// <summary>Gets the singleton <see cref="Unit"/> value.</summary>
    public static readonly Unit Value;

    public override string ToString() => "()";
}
