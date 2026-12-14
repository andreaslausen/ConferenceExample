using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers;

/// <summary>
/// Keeps conference names available for a speaker's submission list. Display data only — see
/// <see cref="Domain.ConferenceManagement.IConferenceReplica"/>.
/// </summary>
public class ConferenceReplicaEventHandler(IConferenceDocumentRepository repository)
{
    public async Task HandleConferenceCreated(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<ConferenceNamePayload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.Save(
            new ConferenceDocument
            {
                Id = storedEvent.AggregateId.ToString(),
                Name = payload.Name,
                Version = storedEvent.Version,
            }
        );
    }

    public async Task HandleConferenceRenamed(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<ConferenceNamePayload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.UpdateName(storedEvent.AggregateId, payload.Name, storedEvent.Version);
    }

    private record ConferenceNamePayload(string Name);
}
