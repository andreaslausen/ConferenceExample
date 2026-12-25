using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SpeakerProfileChanged;

/// <summary>
/// Keeps the local UserId -> SpeakerId index, so the Talk BC can tell whose talks these are without
/// depending on the Speaker BC. Profile content is deliberately not replicated: the Talk BC has no
/// use for it.
/// </summary>
public class SpeakerProfileChangedIntegrationEventHandler(
    ISpeakerReplicaDocumentRepository repository
) : ISpeakerProfileChangedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<SpeakerProfileChangedIntegrationEvent>(
            storedEvent
        );

        return repository.Save(
            new SpeakerReplicaDocument
            {
                Id = message.SpeakerId.ToString(),
                UserId = message.UserId.ToString(),
            }
        );
    }
}
