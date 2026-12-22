namespace ConferenceExample.Conference.Application.GetConferenceProgram;

public record GetConferenceProgramDto(
    Guid TalkId,
    string TalkTitle,
    string SpeakerName,
    IReadOnlyList<string> CoSpeakerNames,
    DateTimeOffset? SlotStart,
    DateTimeOffset? SlotEnd,
    Guid? RoomId,
    string? RoomName,
    string Abstract,
    Guid TalkTypeId,
    string TalkTypeName,
    IReadOnlyList<string> Tags,
    string? Language = null,
    string? Level = null
);
