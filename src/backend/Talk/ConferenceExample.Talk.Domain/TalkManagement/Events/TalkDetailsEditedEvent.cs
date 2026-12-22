using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

/// <summary>
/// The speaker replaced language, level and notes for the organizer as a whole; a value that is
/// <c>null</c> is not stated. Language and level are the names of <see cref="TalkLanguage"/> and
/// <see cref="TalkLevel"/>.
/// </summary>
public record TalkDetailsEditedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    string? Language,
    string? Level,
    string? OrganizerNotes
) : IDomainEvent;
