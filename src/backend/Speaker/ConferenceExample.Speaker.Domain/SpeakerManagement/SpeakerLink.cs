namespace ConferenceExample.Speaker.Domain.SpeakerManagement;

/// <summary>
/// A link on a speaker's profile (web site, blog, social profile): an absolute http or https URL
/// of at most <see cref="MaxLength"/> characters.
/// </summary>
public record SpeakerLink
{
    public const int MaxLength = 200;

    public SpeakerLink(string value)
    {
        if (
            !Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        )
        {
            throw new ArgumentException(
                "A link must be an absolute http or https URL.",
                nameof(value)
            );
        }

        if (value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"A link must not be longer than {MaxLength} characters.",
                nameof(value)
            );
        }

        Value = value;
    }

    public string Value { get; }

    /// <summary>
    /// The link as a client sent it: surrounding white space is dropped, and nothing but white
    /// space means that none was given (<c>null</c>).
    /// </summary>
    public static SpeakerLink? FromOptional(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : new SpeakerLink(trimmed);
    }
}
