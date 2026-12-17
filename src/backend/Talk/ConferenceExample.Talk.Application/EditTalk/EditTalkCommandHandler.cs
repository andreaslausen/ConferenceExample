using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.EditTalk;

public class EditTalkCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider,
    IPublishedProgramReplica publishedProgram
) : IEditTalkCommandHandler
{
    public async Task<Result> Handle(EditTalkCommand command)
    {
        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));
        if (talkResult.IsFailure)
        {
            return talkResult.Error;
        }

        var talk = talkResult.Value;

        // Only the speaker who owns the talk may edit it. Submissions already registered by a
        // conference keep the content they were submitted with — see Talk.SubmitToConference.
        var currentSpeakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (currentSpeakerIdResult.IsFailure)
        {
            return currentSpeakerIdResult.Error;
        }

        var currentSpeakerId = currentSpeakerIdResult.Value;

        var ownershipError = TalkOwnership.CheckOwner(talk, currentSpeakerId, "edit");
        if (ownershipError is not null)
        {
            return ownershipError;
        }

        // The published program shows the talk as it was accepted and does not follow edits.
        if (await publishedProgram.IsInPublishedProgram(talk.Id))
        {
            return TalkInPublishedProgram.Error("changed");
        }

        talk.EditTitle(new TalkTitle(command.Title));
        talk.EditAbstract(new Abstract(command.Abstract));
        talk.EditDetails(
            TalkDetails.FromOptional(command.Language, command.Level, command.OrganizerNotes)
        );

        // Update tags: remove all existing tags and add new ones
        foreach (var existingTag in talk.Tags.ToList())
        {
            talk.RemoveTag(existingTag);
        }

        foreach (var newTag in command.Tags)
        {
            talk.AddTag(new TalkTag(newTag));
        }

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
