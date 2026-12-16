using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RemoveRoom;

public interface IRemoveRoomCommandHandler : IHandler<RemoveRoomCommand, Result>;
