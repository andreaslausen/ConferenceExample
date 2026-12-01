using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AssignTalkToRoom;

public interface IAssignTalkToRoomCommandHandler
{
    Task<Result> Handle(AssignTalkToRoomCommand command);
}
