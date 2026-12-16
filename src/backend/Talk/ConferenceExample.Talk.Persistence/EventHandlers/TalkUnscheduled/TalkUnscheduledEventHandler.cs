using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkUnscheduled;

/// <summary>
/// The conference took a submitted talk out of its schedule, projected back to the speaker.
/// </summary>
public class TalkUnscheduledEventHandler(TalkSubmissionScheduleUpdater scheduleUpdater)
    : ITalkUnscheduledEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        await scheduleUpdater.Apply(storedEvent, document =>
        {
            document.SlotStart = null;
            document.SlotEnd = null;
            document.RoomName = null;
        });
    }
}
