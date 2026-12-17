using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWaitlisted;

/// <summary>
/// The Conference BC's answer to a submission, projected back to the speaker: the talk is neither
/// accepted nor rejected yet. It is raised by the Conference BC, so <c>storedEvent.AggregateId</c>
/// is the ConferenceId and the talk is identified by the payload's TalkId.
/// </summary>
public class TalkWaitlistedEventHandler(TalkSubmissionStatusUpdater statusUpdater)
    : ITalkWaitlistedEventHandler
{
    public Task Handle(StoredEvent storedEvent) =>
        statusUpdater.Apply(storedEvent, SubmissionStatus.Waitlisted, reason: null);
}
