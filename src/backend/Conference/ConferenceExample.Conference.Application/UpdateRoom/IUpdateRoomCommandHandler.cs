using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.UpdateRoom;

public interface IUpdateRoomCommandHandler : IHandler<UpdateRoomCommand, Result>;
