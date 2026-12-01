using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.SubmitTalkToConference;

public class SubmitTalkToConferenceCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : ISubmitTalkToConferenceCommandHandler
{
    public async Task<Result> Handle(SubmitTalkToConferenceCommand command)
    {
        // Whether the conference exists, is accepting submissions, and knows the requested talk
        // type are all the conference's own concerns — the Talk BC keeps no copy of that state to
        // check synchronously. Conference decides asynchronously once this talk's
        // TalkSubmittedToConferenceEvent reaches it, and reports back with either
        // TalkSubmissionRegisteredEvent or TalkSubmissionRejectedEvent.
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

        if (talk.SpeakerId != currentSpeakerId)
        {
            return Error.Forbidden(
                $"Speaker {currentSpeakerId.Value} is not authorized to submit talk {talk.Id.Value}."
            );
        }

        talk.SubmitToConference(
            new ConferenceId(new GuidV7(command.ConferenceId)),
            new TalkTypeId(new GuidV7(command.TalkTypeId))
        );

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
