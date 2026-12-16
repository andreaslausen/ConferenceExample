namespace ConferenceExample.Conference.Domain.ConferenceManagement;

/// <summary>
/// A single conference as the query side sees it: everything needed to answer the detail
/// queries (location, organizer, talk types, rooms, time slots) without loading the aggregate.
/// </summary>
public record ConferenceDetailsReadModel(
    Guid Id,
    string Name,
    DateTimeOffset? Start,
    DateTimeOffset? End,
    string? LocationName,
    string? Street,
    string? City,
    string? State,
    string? PostalCode,
    string? Country,
    OrganizerId OrganizerId,
    string Status,
    IReadOnlyList<ConferenceTalkTypeReadModel> TalkTypes,
    IReadOnlyList<ConferenceRoomReadModel> Rooms,
    IReadOnlyList<ConferenceTimeSlotReadModel> TimeSlots,
    string? Description = null,
    string? Website = null,
    string? SpeakerNotes = null,
    DateTimeOffset? SubmissionDeadline = null
);
