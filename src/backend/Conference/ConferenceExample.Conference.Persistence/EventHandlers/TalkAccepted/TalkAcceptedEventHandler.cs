using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkAccepted;

/// <summary>
/// Keeps the conference's view of the talk in step with the conference's own decision.
/// </summary>
public class TalkAcceptedEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkAcceptedEventHandler
{
    public Task Handle(StoredEvent storedEvent) => updater.Apply(storedEvent, document =>
        {
            document.Status = TalkStatus.Accepted.ToString();
            // Accepting after a rejection takes the rejection, and its reason, back.
            document.DecisionReason = null;
        });
}
