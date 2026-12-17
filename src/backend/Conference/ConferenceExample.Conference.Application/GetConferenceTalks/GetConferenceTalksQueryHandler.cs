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

        // 404, not 403: non-disclosure, see ADR-7 — a non-organizer must not learn that this
        // conference exists or who owns it.
        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.NotFound($"Conference with id {conference.Id} not found.");
        }

        var (talks, totalCount) = await talkReadModelRepository.GetByConferenceId(
            conferenceId,
            query.PageRequest
        );

        var talkTypeNames = conference.TalkTypes.ToDictionary(t => t.Id, t => t.Name);

        var items = talks
            .Select(talk => new GetConferenceTalksDto(
                talk.Id,
                talk.Title,
                talk.Abstract,
                talk.SpeakerId,
                $"{talk.SpeakerFirstName} {talk.SpeakerLastName}".Trim(),
                talk.SpeakerBiography,
                talk.CoSpeakers.Select(c => new GetConferenceTalksCoSpeakerDto(
                        c.SpeakerId,
                        $"{c.FirstName} {c.LastName}".Trim(),
                        c.Biography
                    ))
                    .ToList(),
                talk.Status,
                talk.Tags.ToList(),
                talk.TalkTypeId,
                // A talk type removed after the submission has no name any more.
                talkTypeNames.GetValueOrDefault(talk.TalkTypeId, string.Empty),
                talk.DecisionReason
            ))
            .ToList();

        return (items, totalCount);
    }
}
