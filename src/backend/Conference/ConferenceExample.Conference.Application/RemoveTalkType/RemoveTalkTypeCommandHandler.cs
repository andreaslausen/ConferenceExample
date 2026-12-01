using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RemoveTalkType;

public class RemoveTalkTypeCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IRemoveTalkTypeCommandHandler
{
    public async Task<Result> Handle(RemoveTalkTypeCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        // Check ownership: Only the organizer who created the conference can remove talk types
        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.Forbidden(
                $"User {currentUserId} is not authorized to remove talk types for conference {conference.Id.Value}. Only the organizer who created the conference can remove talk types."
            );
        }

        conference.RemoveTalkType(new TalkTypeId(new GuidV7(command.TalkTypeId)));

        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
