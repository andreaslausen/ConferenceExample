using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

/// <summary>
/// The speaker submits this talk to a conference. Carries the talk's content as a snapshot so both
/// the talk's own submission history and the receiving conference keep what was submitted, even
/// after the talk is edited or deleted.
///
/// <c>SpeakerId</c> is the talk's owner; <c>CoSpeakerIds</c> are the co-speakers at the moment of
/// submission. Co-speakers added or removed later do not change what was submitted.
///
/// The speakers' names and biographies are deliberately not part of this payload: the Conference
/// BC snapshots those from its own speaker projection when it registers the submission, so the
/// Talk BC never has to read another context's profile data to raise one of its own events.
///
/// Events stored before co-speakers existed have no <c>CoSpeakerIds</c>; consumers must treat a
/// missing list as empty.
/// </summary>
public record TalkSubmittedToConferenceEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid ConferenceId,
    Guid TalkTypeId,
    Guid SpeakerId,
    string Title,
    string Abstract,
    List<string> Tags,
    List<Guid> CoSpeakerIds
) : IDomainEvent;
