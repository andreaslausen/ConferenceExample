using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkDetailsEdited;

public class TalkDetailsEditedEventHandler(ITalkDocumentRepository readModelRepository)
    : ITalkDetailsEditedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        readModel.Language = payload.Language;
        readModel.Level = payload.Level;
        readModel.OrganizerNotes = payload.OrganizerNotes;
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(string? Language, string? Level, string? OrganizerNotes);
}
