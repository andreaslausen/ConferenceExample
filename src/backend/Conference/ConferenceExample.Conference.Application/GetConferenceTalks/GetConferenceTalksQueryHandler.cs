using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceTalks;

public class GetConferenceTalksQueryHandler(
    IConferenceTalkReadModelRepository talkReadModelRepository,
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IGetConferenceTalksQueryHandler
{
    public async Task<(IReadOnlyList<GetConferenceTalksDto> Items, int TotalCount)> Handle(
        GetConferenceTalksQuery query
    )
    {
        var conferenceId = new ConferenceId(new GuidV7(query.ConferenceId));
        var conference = await conferenceRepository.GetById(conferenceId);

        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            throw new UnauthorizedAccessException(
                $"User {currentUserId} is not authorized to view talks for conference {conference.Id.Value}. Only the organizer who created the conference can view submitted talks."
            );
        }

        var (talks, totalCount) = await talkReadModelRepository.GetByConferenceId(
            conference.Id,
            query.PageRequest
        );

        var items = talks
            .Select(talk => new GetConferenceTalksDto(
                talk.Id,
                talk.Title,
                talk.Abstract,
                talk.SpeakerId,
                $"{talk.SpeakerFirstName} {talk.SpeakerLastName}".Trim(),
                talk.CoSpeakers.Select(c => new GetConferenceTalksCoSpeakerDto(
                        c.SpeakerId,
                        $"{c.FirstName} {c.LastName}".Trim()
                    ))
                    .ToList(),
                talk.Status,
                talk.Tags.ToList(),
                talk.TalkTypeId
            ))
            .ToList();

        return (items, totalCount);
    }
}
