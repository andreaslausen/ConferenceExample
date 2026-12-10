using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceSchedule;

public class GetConferenceScheduleQueryHandler(
    IConferenceReadModelRepository conferenceReadModelRepository,
    IConferenceTalkReadModelRepository talkReadModelRepository,
    ICurrentUserService currentUserService
) : IGetConferenceScheduleQueryHandler
{
    public async Task<Result<IReadOnlyList<GetConferenceScheduleDto>>> Handle(
        GetConferenceScheduleQuery query
    )
    {
        var conferenceId = new ConferenceId(new GuidV7(query.ConferenceId));
        var conferenceResult = await conferenceReadModelRepository.GetById(conferenceId);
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
                $"User {currentUserId} is not authorized to view the schedule for conference {conference.Id}. Only the organizer who created the conference can view the schedule."
            );
        }

        var talks = await talkReadModelRepository.GetByConferenceId(conferenceId);

        return talks
            .Select(talk => new GetConferenceScheduleDto(
                talk.Id,
                talk.Title,
                talk.Status,
                talk.SlotStart,
                talk.SlotEnd,
                talk.RoomId,
                talk.RoomName
            ))
            .ToList();
    }
}
