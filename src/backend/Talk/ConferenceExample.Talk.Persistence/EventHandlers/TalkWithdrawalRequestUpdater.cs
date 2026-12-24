using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers;

/// <summary>
/// What the handlers of the talk's own withdrawal events have in common: say on the submission
/// document whether the speaker is waiting for the conference's answer. Not a handler itself — each
/// event has its own.
/// </summary>
public class TalkWithdrawalRequestUpdater(ITalkSubmissionDocumentRepository submissionRepository)
{
    public async Task Apply(
        Guid talkId,
        Guid conferenceId,
        long version,
        bool requested,
        DateTimeOffset? refusedAt = null
    )
    {
        var document = await submissionRepository.Get(talkId, conferenceId);
        if (document is null || document.Withdrawn || document.WithdrawalVersion >= version)
        {
            // Not there (the talk was never projected), gone, or a repeat.
            return;
        }

        document.WithdrawalRequested = requested;
        document.WithdrawalVersion = version;
        document.WithdrawalRefusedAt = refusedAt ?? document.WithdrawalRefusedAt;

        await submissionRepository.Update(document);
    }
}
