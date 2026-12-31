using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionScheduleChanged;

/// <summary>
/// The conference's schedule for a submitted talk — time and room as they are now — projected back
/// to the speaker.
/// </summary>
public class SubmissionScheduleChangedIntegrationEventHandler(
    TalkSubmissionScheduleUpdater scheduleUpdater
) : ISubmissionScheduleChangedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message =
            IntegrationEventSerializer.Deserialize<SubmissionScheduleChangedIntegrationEvent>(
                storedEvent
            );

        return scheduleUpdater.Apply(
            message.TalkId,
            message.ConferenceId,
            message.SubmissionVersion,
            storedEvent.Version,
            document =>
            {
                document.SlotStart = message.SlotStart;
                document.SlotEnd = message.SlotEnd;
                document.RoomName = message.RoomName;
            }
        );
    }
}
