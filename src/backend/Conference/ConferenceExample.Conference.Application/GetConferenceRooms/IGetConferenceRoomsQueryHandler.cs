using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceRooms;

public interface IGetConferenceRoomsQueryHandler
    : IHandler<GetConferenceRoomsQuery, Result<IReadOnlyList<GetConferenceRoomsDto>>>;
