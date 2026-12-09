namespace ConferenceExample.Conference.Application.GetConferenceTalks;

public record GetConferenceTalksDto(
    Guid Id,
    string Title,
    string Abstract,
    Guid SpeakerId,
    string SpeakerName,
    IReadOnlyList<GetConferenceTalksCoSpeakerDto> CoSpeakers,
    string Status,
    IReadOnlyList<string> Tags,
    Guid TalkTypeId
);
