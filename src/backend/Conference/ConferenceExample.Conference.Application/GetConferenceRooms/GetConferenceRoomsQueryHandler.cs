using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceRooms;

public class GetConferenceRoomsQueryHandler(
    IConferenceReadModelRepository conferenceReadModelRepository,
    ICurrentUserService currentUserService
) : IGetConferenceRoomsQueryHandler
{
    public async Task<Result<IReadOnlyList<GetConferenceRoomsDto>>> Handle(
        GetConferenceRoomsQuery query
    )
    {
        var conferenceResult = await conferenceReadModelRepository.GetById(
            new ConferenceId(new GuidV7(query.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        // 404, not 403: non-disclosure, see ADR-7 — a non-organizer must not learn that this
        // conference exists or who owns it.
        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.NotFound($"Conference with id {conference.Id} not found.");
        }

        return conference
            .Rooms.Select(r => new GetConferenceRoomsDto(r.Id, r.Name, r.Capacity))
            .ToList();
    }
}
