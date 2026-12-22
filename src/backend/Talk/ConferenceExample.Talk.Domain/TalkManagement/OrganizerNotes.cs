namespace ConferenceExample.Talk.Domain.TalkManagement;

/// <summary>
/// What the speaker wants only the organizer to know about a talk (technical requirements,
/// scheduling wishes, ...): a text of at most <see cref="MaxLength"/> characters. A talk does not
/// have to have notes, so the aggregate takes them as an optional value.
/// </summary>
public record OrganizerNotes
{
    public const int MaxLength = 2000;

    public OrganizerNotes(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(value));
        }

        if (value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"The notes for the organizer must not be longer than {MaxLength} characters.",
                nameof(value)
            );
        }

        Value = value;
    }

    public string Value { get; }

    /// <summary>
    /// The notes as a client sent them: surrounding white space is dropped, and nothing but white
    /// space means that there are none (<c>null</c>).
    /// </summary>
    public static OrganizerNotes? FromOptional(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : new OrganizerNotes(trimmed);
    }
}
