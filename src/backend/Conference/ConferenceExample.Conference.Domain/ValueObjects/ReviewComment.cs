namespace ConferenceExample.Conference.Domain.ValueObjects;

/// <summary>
/// The organizer's internal comment on a submission: a short text of at most
/// <see cref="MaxLength"/> characters that only organizers ever see. A review does not have to
/// have one, so the aggregate takes it as an optional value.
/// </summary>
public record ReviewComment
{
    public const int MaxLength = 2000;

    public ReviewComment(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(value));
        }

        if (value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"The comment must not be longer than {MaxLength} characters.",
                nameof(value)
            );
        }

        Value = value;
    }

    public string Value { get; }

    /// <summary>
    /// The comment as a client sent it: surrounding white space is dropped, and nothing but white
    /// space means that no comment was given (<c>null</c>).
    /// </summary>
    public static ReviewComment? FromOptional(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : new ReviewComment(trimmed);
    }
}
