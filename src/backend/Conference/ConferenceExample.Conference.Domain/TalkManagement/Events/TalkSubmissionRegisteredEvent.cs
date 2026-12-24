using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <summary>
/// The conference accepted a talk into its review queue. Answers the Talk BC's
/// <c>TalkSubmittedToConferenceEvent</c>; the counterpart for a submission that never gets that far
/// is <see cref="TalkSubmissionRejectedEvent"/>. <c>SubmissionVersion</c> names the submission it
/// answers (see <see cref="TalkManagement.SubmissionVersion"/>); older events have none.
/// </summary>
public record TalkSubmissionRegisteredEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkId,
    Guid TalkTypeId,
    long? SubmissionVersion = null
) : IDomainEvent;
