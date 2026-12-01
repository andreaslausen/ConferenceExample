using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.ChangeConferenceStatus;

public class ChangeConferenceStatusCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IChangeConferenceStatusCommandHandler
{
    public async Task<Result> Handle(ChangeConferenceStatusCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        // Check ownership: Only the organizer who created the conference can change its status
        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.Forbidden(
                $"User {currentUserId} is not authorized to change the status of conference {conference.Id.Value}. Only the organizer who created the conference can change its status."
            );
        }

        conference.ChangeStatus(command.NewStatus);
        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
