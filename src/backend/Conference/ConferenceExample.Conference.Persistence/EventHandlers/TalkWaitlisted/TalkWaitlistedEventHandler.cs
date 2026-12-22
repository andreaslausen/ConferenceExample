using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkWaitlisted;

/// <summary>
/// Keeps the conference's view of the talk in step with the conference's own decision.
/// </summary>
public class TalkWaitlistedEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkWaitlistedEventHandler
{
    public Task Handle(StoredEvent storedEvent) => updater.Apply(storedEvent, document =>
        {
            document.Status = TalkStatus.Waitlisted.ToString();
            // A reason belongs to a rejection; any other decision takes it back.
            document.DecisionReason = null;
        });
}
