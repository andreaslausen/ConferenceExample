namespace ConferenceExample.Conference.Application.AddRoom;

public record RoomAddedDto(Guid RoomId, string Name, int? Capacity = null);
