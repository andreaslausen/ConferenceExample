namespace ConferenceExample.Talk.Application.GetTalkById;

public record GetTalkByIdDto(
    Guid Id,
    string Title,
    string Abstract,
    Guid SpeakerId,
    IReadOnlyList<Guid> CoSpeakerIds,
    IReadOnlyList<string> Tags,
    int SubmissionCount,
    IReadOnlyList<Guid> InvitedSpeakerIds,
    string? Language,
    string? Level,
    string? OrganizerNotes
);
