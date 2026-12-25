using ConferenceExample.EventStore;

namespace ConferenceExample.Speaker.Persistence.IntegrationEvents.Published;

/// <summary>
/// A speaker profile was created or changed. Always the profile as a whole. <c>Links</c> are the
/// links besides the website.
/// </summary>
public record SpeakerProfileChangedIntegrationEvent(
    Guid SpeakerId,
    Guid UserId,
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
