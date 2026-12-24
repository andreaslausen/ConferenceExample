using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.WithdrawTalkSubmission;

/// <summary>
/// Asks a conference for one submission of a talk back; the talk itself stays. The speaker may do
/// this as long as the conference has not accepted the talk, because from then on it is part of
/// the conference's plan — and, once the program is published, part of what was announced.
///
/// Only the conference can tell for sure, so this records a request which the conference answers
/// later. The replica is a hint that refuses the obvious cases right away.
/// </summary>
public class WithdrawTalkSubmissionCommandHandler(
    ITalkRepository talkRepository,
    ISubmissionOutcomeReplica submissionOutcome,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IWithdrawTalkSubmissionCommandHandler
{
    public async Task<Result> Handle(WithdrawTalkSubmissionCommand command)
    {
        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));
        if (talkResult.IsFailure)
        {
            return talkResult.Error;
        }

        var talk = talkResult.Value;

        var currentSpeakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (currentSpeakerIdResult.IsFailure)
        {
            return currentSpeakerIdResult.Error;
        }

        var ownershipError = TalkOwnership.CheckOwner(
            talk,
            currentSpeakerIdResult.Value,
            "withdraw a submission of"
        );
        if (ownershipError is not null)
        {
            return ownershipError;
        }

        var conferenceId = new ConferenceId(new GuidV7(command.ConferenceId));

        // What became of the submission is the conference's answer, which the Talk BC only knows
        // through its replica of it. The replica may lag, so it never has the last word: the
        // Conference aggregate refuses the request if the talk has been accepted in the meantime.
        var status = await submissionOutcome.GetStatus(talk.Id, conferenceId);
        if (status is null)
        {
            return Error.NotFound(
                $"Talk {command.TalkId} has not been submitted to conference {command.ConferenceId}."
            );
        }

        if (status == SubmissionStatus.Accepted)
        {
            return Error.Conflict(
                "The submission has been accepted by the conference and can no longer be withdrawn.",
                ErrorCodes.SubmissionAccepted
            );
        }

        if (status == SubmissionStatus.Pending)
        {
            // The conference has not confirmed receipt yet; taking it back now could cross its
            // answer and leave it with a submission the speaker no longer knows about.
            return Error.Conflict(
                "The conference has not confirmed the submission yet. Try again in a moment.",
                ErrorCodes.SubmissionNotConfirmed
            );
        }

        talk.RequestWithdrawal(conferenceId);

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
