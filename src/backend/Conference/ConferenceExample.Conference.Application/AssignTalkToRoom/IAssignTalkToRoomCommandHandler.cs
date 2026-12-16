using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AssignTalkToRoom;

public interface IAssignTalkToRoomCommandHandler : IHandler<AssignTalkToRoomCommand, Result>;
