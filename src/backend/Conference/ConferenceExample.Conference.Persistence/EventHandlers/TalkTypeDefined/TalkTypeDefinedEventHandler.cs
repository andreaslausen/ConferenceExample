using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeDefined;

public class TalkTypeDefinedEventHandler(IConferenceDocumentRepository readModelRepository)
    : ITalkTypeDefinedEventHandler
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
        if (readModel.TalkTypes.All(tt => tt.Id != talkTypeId))
        {
            readModel.TalkTypes.Add(
                new ConferenceDocument.TalkTypeDocument
                {
                    Id = talkTypeId,
                    Name = payload.TalkTypeName,
                    DurationInMinutes = payload.TalkTypeDurationInMinutes,
                }
            );
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid TalkTypeId, string TalkTypeName, int TalkTypeDurationInMinutes);
}
