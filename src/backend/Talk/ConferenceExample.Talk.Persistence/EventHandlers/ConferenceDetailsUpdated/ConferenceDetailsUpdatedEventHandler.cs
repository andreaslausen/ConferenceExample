using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceDetailsUpdated;

/// <summary>
/// Keeps the conference's name available for a speaker's submission list. Display data only — see
/// <see cref="ConferenceExample.Talk.Domain.ConferenceManagement.IConferenceReplica"/>.
/// </summary>
public class ConferenceDetailsUpdatedEventHandler(IConferenceDocumentRepository repository)
    : IConferenceDetailsUpdatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.UpdateName(storedEvent.AggregateId, payload.Name, storedEvent.Version);
    }

    private record Payload(string Name);
}
