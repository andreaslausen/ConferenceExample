using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Conference BC: it keeps a talk it was asked for.
/// </summary>
public record WithdrawalRefusedIntegrationEvent(Guid ConferenceId, Guid TalkId, Guid RequestId)
    : IIntegrationEvent
{
    public static string EventType => "conference.withdrawal-refused.v1";
}
