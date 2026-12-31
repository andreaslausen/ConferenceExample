using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Published;

/// <summary>
/// The conference keeps a talk it was asked for; answers the withdrawal request <c>RequestId</c>.
/// </summary>
public record WithdrawalRefusedIntegrationEvent(Guid ConferenceId, Guid TalkId, Guid RequestId)
    : IIntegrationEvent
{
    public static string EventType => "conference.withdrawal-refused.v1";
}
