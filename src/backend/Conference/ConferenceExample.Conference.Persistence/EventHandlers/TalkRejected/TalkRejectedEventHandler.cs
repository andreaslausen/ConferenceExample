using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkRejected;

/// <summary>
/// Keeps the conference's view of the talk in step with the conference's own decision.
/// </summary>
public class TalkRejectedEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkRejectedEventHandler
{
    public Task Handle(StoredEvent storedEvent) =>
        updater.Apply(storedEvent, document => document.Status = TalkStatus.Rejected.ToString());
}
