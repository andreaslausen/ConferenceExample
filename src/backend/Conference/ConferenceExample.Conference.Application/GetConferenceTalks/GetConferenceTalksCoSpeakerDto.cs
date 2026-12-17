namespace ConferenceExample.Conference.Application.GetConferenceTalks;

public record GetConferenceTalksCoSpeakerDto(
    Guid SpeakerId,
    string SpeakerName,
    string Biography,
    string? Company = null,
    IReadOnlyList<string>? Links = null
);
