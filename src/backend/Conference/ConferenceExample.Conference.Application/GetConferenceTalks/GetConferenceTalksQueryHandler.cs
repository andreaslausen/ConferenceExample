using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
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
            query.PageRequest,
            ToFilter(query)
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
                        c.Biography,
                        c.Company,
                        c.Links ?? []
                    ))
                    .ToList(),
                talk.Status,
                talk.Tags.ToList(),
                talk.TalkTypeId,
                // A talk type removed after the submission has no name any more.
                talkTypeNames.GetValueOrDefault(talk.TalkTypeId, string.Empty),
                talk.DecisionReason,
                talk.Rating,
                talk.ReviewComment,
                talk.SpeakerCompany,
                talk.SpeakerLinks ?? [],
                talk.Language,
                talk.Level,
                talk.OrganizerNotes
            ))
            .ToList();

        return (items, totalCount);
    }

    // Unknown values are ArgumentExceptions (400), as for the other inputs.
    private static ConferenceTalkFilter ToFilter(GetConferenceTalksQuery query)
    {
        TalkStatus? status = null;
        if (query.Status is not null)
        {
            // Only the names, not the numbers an enum parse would take as well.
            if (!Enum.GetNames<TalkStatus>().Contains(query.Status))
            {
                throw new ArgumentException($"Unknown status '{query.Status}'.", nameof(query));
            }

            status = Enum.Parse<TalkStatus>(query.Status);
        }

        if (query.Sort is not null && query.Sort != GetConferenceTalksQuery.SortByRating)
        {
            throw new ArgumentException($"Unknown sort order '{query.Sort}'.", nameof(query));
        }

        return new ConferenceTalkFilter(
            status,
            ReviewRating.FromOptional(query.MinRating),
            query.Sort == GetConferenceTalksQuery.SortByRating
        );
    }
}
