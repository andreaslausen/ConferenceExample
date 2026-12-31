using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// The real repository, except that writing a freshly submitted (Pending) submission fails when
/// <see cref="SubmissionProjectionFault"/> is armed, and that a decision and a withdrawal request
/// are written at the same time when <see cref="SubmissionWriteRace"/> is.
/// </summary>
public class FaultInjectingTalkSubmissionDocumentRepository(
    ITalkSubmissionDocumentRepository inner,
    SubmissionProjectionFault fault,
    SubmissionWriteRace race
) : ITalkSubmissionDocumentRepository
{
    public Task<TalkSubmissionDocument?> Get(Guid talkId, Guid conferenceId) =>
        inner.Get(talkId, conferenceId);

    public Task Save(TalkSubmissionDocument document)
    {
        FailIfArmed(document);
        return inner.Save(document);
    }

    public Task Update(TalkSubmissionDocument document)
    {
        FailIfArmed(document);

        if (document.WithdrawalRequested && document.Status == nameof(SubmissionStatus.Submitted))
            return race.WriteWithdrawalRequest(() => inner.Update(document));

        return document.Status == nameof(SubmissionStatus.Accepted)
            ? race.WriteDecision(() => inner.Update(document))
            : inner.Update(document);
    }

    private void FailIfArmed(TalkSubmissionDocument document)
    {
        var isNewSubmission =
            !document.Withdrawn && document.Status == nameof(SubmissionStatus.Pending);
        if (isNewSubmission && fault.TryTrigger())
        {
            throw new InvalidOperationException("Simulated projection failure.");
        }
    }
}
