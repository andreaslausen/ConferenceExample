using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AcceptTalk;

public class AcceptTalkCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IAcceptTalkCommandHandler
{
    public async Task<Result> Handle(AcceptTalkCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        // Check ownership: Only the organizer who created the conference can accept talks
        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.Forbidden(
                $"User {currentUserId} is not authorized to accept talks for conference {conference.Id.Value}. Only the organizer who created the conference can accept talks."
            );
        }

        conference.AcceptTalk(new TalkId(new GuidV7(command.TalkId)));
        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
