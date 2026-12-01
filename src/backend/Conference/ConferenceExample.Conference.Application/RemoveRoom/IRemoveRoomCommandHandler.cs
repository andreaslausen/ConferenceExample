using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RemoveRoom;

public interface IRemoveRoomCommandHandler
{
    Task<Result> Handle(RemoveRoomCommand command);
}
