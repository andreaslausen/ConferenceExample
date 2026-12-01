using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceRooms;

public class GetConferenceRoomsQueryHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IGetConferenceRoomsQueryHandler
{
    public async Task<Result<IReadOnlyList<GetConferenceRoomsDto>>> Handle(GetConferenceRoomsQuery query)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(query.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.Forbidden(
                $"User {currentUserId} is not authorized to view the rooms for conference {conference.Id.Value}. Only the organizer who created the conference can view the rooms."
            );
        }

        return conference
            .Rooms.Select(r => new GetConferenceRoomsDto(r.Id.Value, r.Name.Value))
            .ToList();
    }
}
