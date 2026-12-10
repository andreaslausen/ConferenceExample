using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceTalks;

public class GetConferenceTalksQueryHandler(
    IConferenceTalkReadModelRepository talkReadModelRepository,
    IConferenceReadModelRepository conferenceReadModelRepository,
    ICurrentUserService currentUserService
) : IGetConferenceTalksQueryHandler
{
    public async Task<Result<(IReadOnlyList<GetConferenceTalksDto> Items, int TotalCount)>> Handle(
        GetConferenceTalksQuery query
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
                $"User {currentUserId} is not authorized to view talks for conference {conference.Id}. Only the organizer who created the conference can view submitted talks."
            );
        }

        var (talks, totalCount) = await talkReadModelRepository.GetByConferenceId(
            conferenceId,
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
