using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotAdded;

public class TimeSlotAddedEventHandler(IConferenceDocumentRepository readModelRepository)
    : ITimeSlotAddedEventHandler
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
        if (readModel.TimeSlots.All(s => s.Id != timeSlotId))
        {
            readModel.TimeSlots.Add(
                new ConferenceDocument.TimeSlotDocument
                {
                    Id = timeSlotId,
                    Start = payload.SlotStart,
                    End = payload.SlotEnd,
                }
            );
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid TimeSlotId, DateTimeOffset SlotStart, DateTimeOffset SlotEnd);
}
