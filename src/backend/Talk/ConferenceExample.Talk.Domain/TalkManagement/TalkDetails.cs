namespace ConferenceExample.Talk.Domain.TalkManagement;

/// <summary>
/// The optional details of a talk beyond title, abstract and tags: the language, the level and the
/// notes for the organizer. All three are replaced together.
/// </summary>
public record TalkDetails(TalkLanguage? Language, TalkLevel? Level, OrganizerNotes? Notes)
{
    public static readonly TalkDetails None = new(null, null, null);

    /// <summary>
    /// The details as a client or an event carries them: language and level by the name of the
    /// member (an unknown name, or a number, is an <see cref="ArgumentException"/>), the notes as
    /// text. A missing or blank value means "not stated".
    /// </summary>
    public static TalkDetails FromOptional(string? language, string? level, string? notes) =>
        new(
            ParseOptional<TalkLanguage>(language, nameof(language)),
            ParseOptional<TalkLevel>(level, nameof(level)),
            OrganizerNotes.FromOptional(notes)
        );

    private static T? ParseOptional<T>(string? value, string parameterName)
        where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        // Only the names, not the numbers an enum parse would take as well.
        return Enum.GetNames<T>().Contains(value)
            ? Enum.Parse<T>(value)
            : throw new ArgumentException($"Unknown {typeof(T).Name} '{value}'.", parameterName);
    }
}
