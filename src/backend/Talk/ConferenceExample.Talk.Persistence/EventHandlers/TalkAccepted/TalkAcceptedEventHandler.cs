using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkAccepted;

/// <summary>
/// The Conference BC's answer to a submission, projected back to the speaker. It is raised by the
/// Conference BC, so <c>storedEvent.AggregateId</c> is the ConferenceId and the talk is identified
/// by the payload's TalkId.
/// </summary>
public class TalkAcceptedEventHandler(TalkSubmissionStatusUpdater statusUpdater)
    : ITalkAcceptedEventHandler
{
    public Task Handle(StoredEvent storedEvent) =>
        statusUpdater.Apply(storedEvent, SubmissionStatus.Accepted, reason: null);
}
