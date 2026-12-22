using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement;

namespace ConferenceExample.Talk.Application.GetCoSpeakerInvitations;

/// <summary>
/// The invitations of the signed-in speaker. A speaker without a profile cannot have been invited
/// and gets an empty list.
/// </summary>
public class GetCoSpeakerInvitationsQueryHandler(
    ITalkReadModelRepository talkReadModelRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IGetCoSpeakerInvitationsQueryHandler
{
    public async Task<Result<IReadOnlyList<GetCoSpeakerInvitationsDto>>> Handle(
        GetCoSpeakerInvitationsQuery query
    )
    {
        var speakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (speakerIdResult.IsFailure)
        {
            return speakerIdResult.Error.Code == ErrorCodes.SpeakerProfileRequired
                ? Array.Empty<GetCoSpeakerInvitationsDto>()
                : speakerIdResult.Error;
        }

        var talks = await talkReadModelRepository.GetInvitedTo(speakerIdResult.Value);

        return talks
            .Select(talk => new GetCoSpeakerInvitationsDto(
                talk.Id,
                talk.Title,
                talk.Abstract,
                talk.SpeakerId
            ))
            .ToList();
    }
}
