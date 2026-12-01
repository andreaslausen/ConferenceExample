using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RenameConference;

public class RenameConferenceCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IRenameConferenceCommandHandler
{
    public async Task<Result> Handle(RenameConferenceCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.Id))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        // Check ownership: Only the organizer who created the conference can rename it
        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.Forbidden(
                $"User {currentUserId} is not authorized to rename conference {conference.Id.Value}. Only the organizer who created the conference can rename it."
            );
        }

        conference.Rename(new Text(command.Name));
        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
