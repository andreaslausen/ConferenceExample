using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeRemoved;

public class TalkTypeRemovedEventHandler(IConferenceDocumentRepository readModelRepository)
    : ITalkTypeRemovedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var talkTypeId = payload.TalkTypeId.ToString();
        readModel.TalkTypes.RemoveAll(tt => tt.Id == talkTypeId);

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid TalkTypeId);
}
