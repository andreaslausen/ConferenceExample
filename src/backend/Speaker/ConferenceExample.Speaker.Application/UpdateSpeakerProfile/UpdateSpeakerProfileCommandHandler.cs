using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.SpeakerManagement;
using ConferenceExample.Speaker.Domain.ValueObjects;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;

namespace ConferenceExample.Speaker.Application.UpdateSpeakerProfile;

public class UpdateSpeakerProfileCommandHandler(
    ISpeakerRepository speakerRepository,
    ISpeakerLookup speakerLookup,
    ICurrentUserService currentUserService
) : IUpdateSpeakerProfileCommandHandler
{
    public async Task<Result> Handle(UpdateSpeakerProfileCommand command)
    {
        var userId = new UserId(new GuidV7(currentUserService.GetCurrentUserId()));

        var speakerId = await speakerLookup.FindSpeakerIdByUserId(userId);
        if (speakerId is null)
        {
            return Error.NotFound("No speaker profile exists for this account.");
        }

        var speakerResult = await speakerRepository.GetById(speakerId);
        if (speakerResult.IsFailure)
        {
            return speakerResult.Error;
        }

        var speaker = speakerResult.Value;

        speaker.UpdateProfile(
            new Name(command.FirstName, command.LastName),
            new SpeakerBiography(command.Biography),
            SpeakerCompany.FromOptional(command.Company),
            SpeakerLinks.FromOptional(command.Website, command.Links)
        );

        await speakerRepository.Save(speaker);

        return Result.Success();
    }
}
