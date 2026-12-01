using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.RoomManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AddRoom;

public class AddRoomCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IAddRoomCommandHandler
{
    public async Task<Result<RoomAddedDto>> Handle(AddRoomCommand command)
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

        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.Forbidden(
                $"User {currentUserId} is not authorized to add rooms to conference {conference.Id.Value}."
            );
        }

        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text(command.Name));

        await conferenceRepository.Save(conference);

        return new RoomAddedDto(roomId.Value, command.Name);
    }
}
