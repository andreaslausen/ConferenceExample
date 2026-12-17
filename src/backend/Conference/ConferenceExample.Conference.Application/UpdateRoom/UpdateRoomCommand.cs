namespace ConferenceExample.Conference.Application.UpdateRoom;

public record UpdateRoomCommand(Guid ConferenceId, Guid RoomId, string Name, int? Capacity);
