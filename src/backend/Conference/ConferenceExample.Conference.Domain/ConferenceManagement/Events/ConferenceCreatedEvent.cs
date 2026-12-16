using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.ConferenceManagement.Events;

/// <summary>
/// Events stored before the description, website, speaker notes and submission deadline existed
/// carry none of them.
/// </summary>
public record ConferenceCreatedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    string Name,
    DateTimeOffset? Start,
    DateTimeOffset? End,
    string? LocationName,
    string? Street,
    string? City,
    string? State,
    string? PostalCode,
    string? Country,
    Guid OrganizerId,
    string Status,
    string? Description = null,
    string? Website = null,
    string? SpeakerNotes = null,
    DateTimeOffset? SubmissionDeadline = null
) : IDomainEvent;
