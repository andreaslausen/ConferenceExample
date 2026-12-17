using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceStatusChanged;

/// <summary>
/// Notes the conference's status: a conference that has ended its call for speakers is no longer
/// offered a submission.
/// </summary>
public class ConferenceStatusChangedEventHandler(IConferenceDocumentRepository repository)
    : IConferenceStatusChangedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.UpdateStatus(storedEvent.AggregateId, payload.Status, storedEvent.Version);
    }

    private record Payload(string Status);
}
