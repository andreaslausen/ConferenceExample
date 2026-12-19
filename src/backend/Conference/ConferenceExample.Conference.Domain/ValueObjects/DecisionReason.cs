namespace ConferenceExample.Conference.Domain.ValueObjects;

/// <summary>
/// Why the organizer rejected a talk, in the organizer's own words: a short text of at most
/// <see cref="MaxLength"/> characters. A rejection does not have to give one, so the aggregate
/// takes it as an optional value.
/// </summary>
public record DecisionReason
{
    public const int MaxLength = 1000;

    public DecisionReason(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(value));
        }

        if (value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"The reason must not be longer than {MaxLength} characters.",
                nameof(value)
            );
        }

        Value = value;
    }

    public string Value { get; }

    /// <summary>
    /// The reason as a client sent it: surrounding white space is dropped, and nothing but white
    /// space means that no reason was given (<c>null</c>).
    /// </summary>
    public static DecisionReason? FromOptional(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : new DecisionReason(trimmed);
    }
}
