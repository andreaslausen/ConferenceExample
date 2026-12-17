namespace ConferenceExample.Talk.Application.EditTalk;

/// <summary>
/// Replaces the talk's content as a whole: a language, level or note that is not sent is taken away.
/// </summary>
public record EditTalkDto(
    string Title,
    string Abstract,
    IReadOnlyList<string> Tags,
    string? Language = null,
    string? Level = null,
    string? OrganizerNotes = null
);
