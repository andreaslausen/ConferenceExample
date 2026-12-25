using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Speaker BC: a speaker's profile.
/// </summary>
public record SpeakerProfileChangedIntegrationEvent(
    Guid SpeakerId,
    string FirstName,
    string LastName,
    string Biography,
    string? Company,
    string? Website,
    List<string> Links
) : IIntegrationEvent
{
    public static string EventType => "speaker.speaker-profile-changed.v1";
}
