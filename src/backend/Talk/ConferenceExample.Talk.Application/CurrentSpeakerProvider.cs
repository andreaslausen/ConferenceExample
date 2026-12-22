using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application;

public class CurrentSpeakerProvider(
    ISpeakerReplica speakerReplica,
    ICurrentUserService currentUserService
) : ICurrentSpeakerProvider
{
    public async Task<Result<SpeakerId>> GetCurrentSpeakerId()
    {
        var userId = new UserId(new GuidV7(currentUserService.GetCurrentUserId()));

        var speakerId = await speakerReplica.FindSpeakerIdByUserId(userId);

        if (speakerId is null)
        {
            return Error.NotFound(
                "No speaker profile exists for this account. Create a speaker profile first.",
                ErrorCodes.SpeakerProfileRequired
            );
        }

        return speakerId;
    }
}
