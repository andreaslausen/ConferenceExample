using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceRooms;

public interface IGetConferenceRoomsQueryHandler
{
    Task<Result<IReadOnlyList<GetConferenceRoomsDto>>> Handle(GetConferenceRoomsQuery query);
}
