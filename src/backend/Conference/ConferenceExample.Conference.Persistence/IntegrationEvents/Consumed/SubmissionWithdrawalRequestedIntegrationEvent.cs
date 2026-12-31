using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Talk BC: a speaker asks for a submission back.
/// </summary>
public record SubmissionWithdrawalRequestedIntegrationEvent(
    Guid TalkId,
    Guid ConferenceId,
    Guid RequestId
) : IIntegrationEvent
{
    public static string EventType => "talk.submission-withdrawal-requested.v1";
}
