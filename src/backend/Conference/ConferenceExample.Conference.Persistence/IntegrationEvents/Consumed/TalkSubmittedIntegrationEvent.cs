using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Talk BC: a speaker submits a talk here.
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
