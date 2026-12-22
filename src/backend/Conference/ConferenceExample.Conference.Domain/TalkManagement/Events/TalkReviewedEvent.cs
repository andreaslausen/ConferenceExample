using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <param name="Rating">The organizer's rating from 1 to 5 stars, if they gave one.</param>
/// <param name="Comment">The organizer's internal comment, if they gave one.</param>
public record TalkReviewedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkId,
    int? Rating,
    string? Comment
) : IDomainEvent;
