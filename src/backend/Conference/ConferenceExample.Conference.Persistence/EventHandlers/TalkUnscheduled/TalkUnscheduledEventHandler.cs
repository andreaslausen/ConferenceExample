using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkUnscheduled;

/// <summary>
/// Keeps the conference's view of the talk in step with the conference's own decision: the talk
/// has neither a time nor a room any more.
/// </summary>
public class TalkUnscheduledEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkUnscheduledEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        await updater.Apply(storedEvent, document =>
        {
            document.SlotStart = null;
            document.SlotEnd = null;
            document.RoomId = null;
            document.RoomName = null;
        });
    }
}
