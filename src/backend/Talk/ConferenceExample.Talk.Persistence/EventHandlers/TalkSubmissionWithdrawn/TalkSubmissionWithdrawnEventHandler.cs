using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionWithdrawn;

/// <summary>
/// The conference gave the submission back (Conference BC), so the talk forgets it.
/// </summary>
public class TalkSubmissionWithdrawnEventHandler(TalkWithdrawalAnswer withdrawalAnswer)
    : ITalkSubmissionWithdrawnEventHandler
{
    public Task Handle(StoredEvent storedEvent) =>
        withdrawalAnswer.Apply(storedEvent, (talk, conferenceId, requestId) =>
            talk.ConfirmWithdrawal(conferenceId, requestId)
        );
}
