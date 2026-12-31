using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Published;

/// <summary>
/// A speaker submitted a talk to a conference: what was submitted, as a snapshot, and who was
/// involved at that moment. <c>SubmissionVersion</c> tells this submission apart from later ones;
/// the conference names it in its answer.
/// </summary>
public record TalkSubmittedIntegrationEvent(
    Guid TalkId,
    Guid ConferenceId,
    Guid TalkTypeId,
    long SubmissionVersion,
    DateTimeOffset SubmittedAt,
    Guid SpeakerId,
    List<Guid> CoSpeakerIds,
    string Title,
    string Abstract,
    List<string> Tags,
    string? Language,
    string? Level,
    string? OrganizerNotes
) : IIntegrationEvent
{
    public static string EventType => "talk.talk-submitted.v1";
}
