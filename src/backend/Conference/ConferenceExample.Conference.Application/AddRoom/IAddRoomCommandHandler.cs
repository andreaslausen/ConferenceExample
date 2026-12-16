using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AddRoom;

public interface IAddRoomCommandHandler : IHandler<AddRoomCommand, Result<RoomAddedDto>>;
