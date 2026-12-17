namespace ConferenceExample.Conference.Application.GetConferenceTalks;

public record GetConferenceTalksDto(
    Guid Id,
    string Title,
    string Abstract,
    Guid SpeakerId,
    string SpeakerName,
    string SpeakerBiography,
    IReadOnlyList<GetConferenceTalksCoSpeakerDto> CoSpeakers,
    string Status,
    IReadOnlyList<string> Tags,
    Guid TalkTypeId,
    string TalkTypeName,
    string? DecisionReason = null,
    int? Rating = null,
    string? ReviewComment = null
);
