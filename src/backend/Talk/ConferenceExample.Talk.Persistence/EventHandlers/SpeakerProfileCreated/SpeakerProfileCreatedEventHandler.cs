using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.SpeakerProfileCreated;

/// <summary>
/// Projects the Speaker BC's SpeakerProfileCreatedEvent into the local UserId -> SpeakerId index,
/// so the Talk BC can tell whose talks these are without depending on the Speaker BC directly.
/// Profile content is deliberately not replicated: the Talk BC has no use for it.
/// </summary>
public class SpeakerProfileCreatedEventHandler(ISpeakerReplicaDocumentRepository repository)
    : ISpeakerProfileCreatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.Save(
            new SpeakerReplicaDocument
            {
                Id = storedEvent.AggregateId.ToString(),
                UserId = payload.UserId.ToString(),
            }
        );
    }

    private record Payload(Guid UserId);
}
