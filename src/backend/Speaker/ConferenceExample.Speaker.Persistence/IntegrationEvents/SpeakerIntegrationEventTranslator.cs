using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.SpeakerManagement.Events;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;
using ConferenceExample.Speaker.Persistence.IntegrationEvents.Published;
using SpeakerAggregate = ConferenceExample.Speaker.Domain.SpeakerManagement.Speaker;

namespace ConferenceExample.Speaker.Persistence.IntegrationEvents;

/// <summary>
/// The one place that decides what the Speaker BC tells the other contexts: however a profile was
/// changed, they hear of it as it is afterwards.
/// </summary>
public static class SpeakerIntegrationEventTranslator
{
    /// <param name="speaker">The aggregate with the new events already applied.</param>
    /// <param name="events">The new domain events, in the order they were raised.</param>
    /// <param name="storedVersion">The stream version before these events.</param>
    public static IReadOnlyList<StoredEvent> Translate(
        SpeakerAggregate speaker,
        IReadOnlyList<IDomainEvent> events,
        long storedVersion
    )
    {
        var lastChange = events.LastOrDefault(e =>
            e is SpeakerProfileCreatedEvent or SpeakerProfileUpdatedEvent
        );
        if (lastChange is null)
        {
            return [];
        }

        var profile = new SpeakerProfileChangedIntegrationEvent(
            lastChange.AggregateId,
            speaker.UserId.Value,
            speaker.Name.FirstName,
            speaker.Name.LastName,
            speaker.Biography.Content,
            speaker.Company?.Value,
            speaker.Links.Website?.Value,
            [.. speaker.Links.Additional.Select(l => l.Value)]
        );

        return
        [
            IntegrationEventSerializer.ToMessage(
                profile,
                lastChange.AggregateId,
                storedVersion + events.Count,
                lastChange.OccurredAt,
                GuidV7.NewGuid().Value
            ),
        ];
    }
}
