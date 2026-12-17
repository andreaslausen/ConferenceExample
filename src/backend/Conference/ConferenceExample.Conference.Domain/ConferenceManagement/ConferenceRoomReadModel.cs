namespace ConferenceExample.Conference.Domain.ConferenceManagement;

public record ConferenceRoomReadModel(Guid Id, string Name, int? Capacity = null);
