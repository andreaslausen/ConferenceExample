using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceById;

public class GetConferenceByIdQueryHandler(
    IConferenceReadModelRepository conferenceReadModelRepository,
    IConferenceTalkReadModelRepository talkReadModelRepository,
    ICurrentUserService currentUserService
) : IGetConferenceByIdQueryHandler
{
    public async Task<Result<GetConferenceByIdDto>> Handle(GetConferenceByIdQuery query)
    {
        var conferenceId = new ConferenceId(new GuidV7(query.ConferenceId));
        var conferenceResult = await conferenceReadModelRepository.GetById(conferenceId);
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        if (conference.Status == nameof(ConferenceStatus.Draft) && !IsOrganizer(conference))
        {
            // Drafts are invisible to everyone but the organizer — indistinguishable from "missing".
            return Error.NotFound($"Conference with id {conference.Id} not found.");
        }

        var talks = await talkReadModelRepository.GetByConferenceId(conferenceId);
        var acceptedTalks = talks.Where(t => t.Status == nameof(TalkStatus.Accepted)).ToList();

        return new GetConferenceByIdDto
        {
            Id = conference.Id,
            Name = conference.Name,
            StartDate = conference.Start,
            EndDate = conference.End,
            LocationName = conference.LocationName,
            Street = conference.Street,
            City = conference.City,
            State = conference.State,
            PostalCode = conference.PostalCode,
            Country = conference.Country,
            Description = conference.Description,
            Website = conference.Website,
            SpeakerNotes = conference.SpeakerNotes,
            SubmissionDeadline = conference.SubmissionDeadline,
            OrganizerId = conference.OrganizerId.Value.Value,
            Status = conference.Status,
            TalkTypesCount = conference.TalkTypes.Count,
            TalksCount = talks.Count,
            AcceptedTalksCount = acceptedTalks.Count,
            UnscheduledAcceptedTalksCount = acceptedTalks.Count(t =>
                t.SlotStart is null || t.RoomId is null
            ),
        };
    }

    private bool IsOrganizer(ConferenceDetailsReadModel conference)
    {
        try
        {
            var currentOrganizerId = new OrganizerId(
                new GuidV7(currentUserService.GetCurrentUserId())
            );
            return conference.OrganizerId.Value == currentOrganizerId.Value;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
