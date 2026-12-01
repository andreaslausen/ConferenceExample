using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AddRoom;

public interface IAddRoomCommandHandler
{
    Task<Result<RoomAddedDto>> Handle(AddRoomCommand command);
}
