using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotRemoved;

public class TimeSlotRemovedEventHandler(IConferenceDocumentRepository readModelRepository)
    : ITimeSlotRemovedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var timeSlotId = payload.TimeSlotId.ToString();
        readModel.TimeSlots.RemoveAll(s => s.Id == timeSlotId);

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid TimeSlotId);
}
