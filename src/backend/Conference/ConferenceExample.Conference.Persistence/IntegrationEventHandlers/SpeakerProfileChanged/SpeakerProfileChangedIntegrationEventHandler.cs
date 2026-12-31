using ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEventHandlers.SpeakerProfileChanged;

/// <summary>
/// Keeps the Conference BC's copy of the speaker's profile current, so a submission can be stamped
/// with who the speaker was at the moment it was registered.
/// </summary>
public class SpeakerProfileChangedIntegrationEventHandler(ISpeakerDocumentRepository repository)
    : ISpeakerProfileChangedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<SpeakerProfileChangedIntegrationEvent>(
            storedEvent
        );

        return repository.Save(
            new SpeakerDocument
            {
                Id = message.SpeakerId.ToString(),
                FirstName = message.FirstName,
                LastName = message.LastName,
                Biography = message.Biography,
                Company = message.Company,
                Links = SpeakerLinkList.From(message.Website, message.Links),
                Version = storedEvent.Version,
            }
        );
    }
}
