namespace ConferenceExample.Speaker.Domain.SpeakerManagement;

/// <summary>
/// The company or organization a speaker appears for: a short text of at most
/// <see cref="MaxLength"/> characters. A profile does not have to have one, so the aggregate takes
/// it as an optional value.
/// </summary>
public record SpeakerCompany
{
    public const int MaxLength = 100;

    public SpeakerCompany(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(value));
        }

        if (value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"The company must not be longer than {MaxLength} characters.",
                nameof(value)
            );
        }

        Value = value;
    }

    public string Value { get; }

    /// <summary>
    /// The company as a client sent it: surrounding white space is dropped, and nothing but white
    /// space means that none was given (<c>null</c>).
    /// </summary>
    public static SpeakerCompany? FromOptional(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : new SpeakerCompany(trimmed);
    }
}
