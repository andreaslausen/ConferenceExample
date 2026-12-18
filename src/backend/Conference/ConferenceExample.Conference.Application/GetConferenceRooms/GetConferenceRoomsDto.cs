namespace ConferenceExample.Conference.Application.GetConferenceRooms;

public record GetConferenceRoomsDto(Guid Id, string Name, int? Capacity = null);
