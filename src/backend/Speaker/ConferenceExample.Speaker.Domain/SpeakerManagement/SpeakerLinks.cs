namespace ConferenceExample.Speaker.Domain.SpeakerManagement;

/// <summary>
/// What a speaker links to from their profile: an optional web site and up to
/// <see cref="MaxAdditionalLinks"/> further links.
/// </summary>
public record SpeakerLinks
{
    public const int MaxAdditionalLinks = 3;

    public static readonly SpeakerLinks None = new(null, []);

    public SpeakerLinks(SpeakerLink? website, IReadOnlyList<SpeakerLink> additional)
    {
        ArgumentNullException.ThrowIfNull(additional);

        if (additional.Count > MaxAdditionalLinks)
        {
            throw new ArgumentException(
                $"A profile can have at most {MaxAdditionalLinks} further links.",
                nameof(additional)
            );
        }

        Website = website;
        Additional = additional;
    }

    public SpeakerLink? Website { get; }

    public IReadOnlyList<SpeakerLink> Additional { get; }

    /// <summary>
    /// The links as a client sent them: blank entries are left out, each other entry must be a
    /// valid link, and there may be at most <see cref="MaxAdditionalLinks"/> of them besides the
    /// web site.
    /// </summary>
    public static SpeakerLinks FromOptional(string? website, IEnumerable<string>? additional) =>
        new(
            SpeakerLink.FromOptional(website),
            (additional ?? []).Select(SpeakerLink.FromOptional).OfType<SpeakerLink>().ToList()
        );
}
