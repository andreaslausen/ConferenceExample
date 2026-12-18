using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.RoomUpdated;

public class RoomUpdatedEventHandler(IConferenceDocumentRepository readModelRepository)
    : IRoomUpdatedEventHandler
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
        var room = readModel.Rooms.FirstOrDefault(r => r.Id == roomId);
        if (room is not null)
        {
            room.Name = payload.RoomName;
            room.Capacity = payload.Capacity;
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid RoomId, string RoomName, int? Capacity);
}
