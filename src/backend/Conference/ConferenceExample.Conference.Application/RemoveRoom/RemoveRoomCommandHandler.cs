using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.RoomManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.RemoveRoom;

public class RemoveRoomCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IRemoveRoomCommandHandler
{
    public async Task<Result> Handle(RemoveRoomCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        // 404, not 403: non-disclosure, see ADR-7 — a non-organizer must not learn that this
        // conference exists or who owns it.
        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.NotFound($"Conference with id {conference.Id.Value} not found.");
        }

        conference.RemoveRoom(new RoomId(new GuidV7(command.RoomId)));
        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
