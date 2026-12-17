using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeUpdated;

public class TalkTypeUpdatedEventHandler(IConferenceDocumentRepository readModelRepository)
    : ITalkTypeUpdatedEventHandler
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
        var talkType = readModel.TalkTypes.FirstOrDefault(tt => tt.Id == talkTypeId);
        if (talkType is not null)
        {
            talkType.Name = payload.TalkTypeName;
            talkType.DurationInMinutes = payload.TalkTypeDurationInMinutes;
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid TalkTypeId, string TalkTypeName, int TalkTypeDurationInMinutes);
}
