using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers;

/// <summary>
/// Writes a talk's time and room onto the submission document the speaker reads. The conference's
/// stream version is kept in <see cref="TalkSubmissionDocument.ScheduleVersion"/>, separate from the
/// submission's status, so a message that is delivered again — or late — does not undo a newer
/// scheduling.
/// </summary>
public class TalkSubmissionScheduleUpdater(
    ITalkSubmissionDocumentRepository submissionRepository,
    TimeProvider timeProvider
)
{
    public async Task Apply(
        Guid talkId,
        Guid conferenceId,
        long version,
        Action<TalkSubmissionDocument> schedule
    )
    {
        var document = await submissionRepository.Get(talkId, conferenceId);
        if (document is null)
        {
            // The talk can only be scheduled after its submission was registered, so the
            // document is merely late. Failing retries this delivery instead of dropping it.
            throw new InvalidOperationException(
                $"No submission of talk {talkId} to conference {conferenceId} has been projected yet."
            );
        }

        if (document.Withdrawn || document.ScheduleVersion >= version)
            return;

        schedule(document);
        document.ScheduleVersion = version;
        document.ScheduleChangedAt = timeProvider.GetUtcNow();

        await submissionRepository.Update(document);
    }
}
