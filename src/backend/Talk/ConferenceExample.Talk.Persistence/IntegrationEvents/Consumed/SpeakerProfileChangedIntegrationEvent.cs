using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Speaker BC: which profile belongs to which account. The Talk BC needs nothing else of it.
/// </summary>
public record SpeakerProfileChangedIntegrationEvent(Guid SpeakerId, Guid UserId) : IIntegrationEvent
{
    public static string EventType => "speaker.speaker-profile-changed.v1";
}
