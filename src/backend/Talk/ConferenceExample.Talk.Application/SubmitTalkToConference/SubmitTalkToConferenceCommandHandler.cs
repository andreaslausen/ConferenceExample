using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.SubmitTalkToConference;

public class SubmitTalkToConferenceCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider,
    ISubmissionWindowReplica submissionWindow,
    TimeProvider timeProvider
) : ISubmitTalkToConferenceCommandHandler
{
    public async Task<Result> Handle(SubmitTalkToConferenceCommand command)
    {
        // Whether the conference exists, is accepting submissions, and knows the requested talk
        // type are the conference's own concerns. It decides asynchronously once this talk's
        // TalkSubmittedToConferenceEvent reaches it, and reports back with either
        // TalkSubmissionRegisteredEvent or TalkSubmissionRejectedEvent. The one thing the Talk BC
        // can tell right away is that a conference is known to be past its call for speakers (or its
        // submission deadline); that
        // is refused here so the speaker hears it from the request instead of from a late status.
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

        var currentSpeakerId = currentSpeakerIdResult.Value;

        var ownershipError = TalkOwnership.CheckOwner(talk, currentSpeakerId, "submit");
        if (ownershipError is not null)
        {
            return ownershipError;
        }

        var conferenceId = new ConferenceId(new GuidV7(command.ConferenceId));

        if (await submissionWindow.IsClosedForSubmissions(conferenceId, timeProvider.GetUtcNow()))
        {
            return Error.Conflict(
                $"Conference {command.ConferenceId} is no longer accepting talk submissions.",
                ErrorCodes.ConferenceNotAcceptingSubmissions
            );
        }

        talk.SubmitToConference(conferenceId, new TalkTypeId(new GuidV7(command.TalkTypeId)));

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
