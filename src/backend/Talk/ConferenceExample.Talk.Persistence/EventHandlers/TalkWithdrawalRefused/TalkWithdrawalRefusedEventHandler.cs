using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRefused;

/// <summary>
/// The conference keeps the talk (Conference BC), so the talk keeps the submission.
/// </summary>
public class TalkWithdrawalRefusedEventHandler(TalkWithdrawalAnswer withdrawalAnswer)
    : ITalkWithdrawalRefusedEventHandler
{
    public Task Handle(StoredEvent storedEvent) =>
        withdrawalAnswer.Apply(storedEvent, (talk, conferenceId, requestId) =>
            talk.KeepSubmission(conferenceId, requestId)
        );
}
