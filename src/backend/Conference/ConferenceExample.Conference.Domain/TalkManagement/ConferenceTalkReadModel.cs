namespace ConferenceExample.Conference.Domain.TalkManagement;

public record ConferenceTalkReadModel(
    Guid Id,
    string Title,
    string Abstract,
    Guid SpeakerId,
    string SpeakerFirstName,
    string SpeakerLastName,
    string SpeakerBiography,
    IReadOnlyList<ConferenceTalkCoSpeaker> CoSpeakers,
    string Status,
    IReadOnlyList<string> Tags,
    Guid TalkTypeId,
    DateTimeOffset? SlotStart,
    DateTimeOffset? SlotEnd,
    Guid? RoomId,
    string? RoomName,
    string? DecisionReason = null,
    int? Rating = null,
    string? ReviewComment = null
);
