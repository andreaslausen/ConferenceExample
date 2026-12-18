using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.RoomAdded;

public class RoomAddedEventHandler(IConferenceDocumentRepository readModelRepository)
    : IRoomAddedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var roomId = payload.RoomId.ToString();
        if (readModel.Rooms.All(r => r.Id != roomId))
        {
            readModel.Rooms.Add(
                new ConferenceDocument.RoomDocument
                {
                    Id = roomId,
                    Name = payload.RoomName,
                    Capacity = payload.Capacity,
                }
            );
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid RoomId, string RoomName, int? Capacity = null);
}
