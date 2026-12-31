using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers;

/// <summary>
/// Finds the submission document a message of the Conference BC is about. These messages name the
/// submission, as a talk can be submitted to the same conference again after it was withdrawn. The
/// answers to a withdrawal request name the request instead and go to the talk itself (see
/// <see cref="TalkWithdrawalAnswer"/>).
/// </summary>
internal static class AnsweredSubmission
{
    /// <returns>
    /// <c>null</c> if the speaker has taken that submission back since, so the message no longer
    /// matters.
    /// </returns>
    /// <exception cref="NotProjectedYetException">
    /// The submission is not projected yet. The message comes from the conference's stream and the
    /// document from the talk's, so it can overtake the document. Failing retries the delivery
    /// instead of dropping the message for good.
    /// </exception>
    public static async Task<TalkSubmissionDocument?> GetAnswered(
        this ITalkSubmissionDocumentRepository repository,
        Guid talkId,
        Guid conferenceId,
        long submissionVersion
    )
    {
        var document = await repository.Get(talkId, conferenceId);

        // A withdrawn marker from before submissions were told apart does not name its submission,
        // but any later submission is newer than its withdrawal request.
        var projected = document?.SubmissionVersion
            ?? (document is { Withdrawn: true } ? document.WithdrawalVersion : null);

        if (document is null || submissionVersion > projected)
        {
            throw new NotProjectedYetException(
                $"Submission {submissionVersion} of talk {talkId} to conference {conferenceId} has not been projected yet."
            );
        }

        return document.Withdrawn || submissionVersion < projected ? null : document;
    }
}
