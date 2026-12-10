using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceById;

public class GetConferenceByIdQueryHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IGetConferenceByIdQueryHandler
{
    public async Task<Result<GetConferenceByIdDto>> Handle(GetConferenceByIdQuery query)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(query.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        if (conference.Status == ConferenceStatus.Draft && !IsOrganizer(conference))
        {
            // Drafts are invisible to everyone but the organizer — indistinguishable from "missing".
            return Error.NotFound($"Conference with id {conference.Id.Value} not found.");
        }

        var talkTypesCount = conference.TalkTypes.Count;
        var talksCount = conference.Talks.Count;
        var acceptedTalksCount = conference.Talks.Count(t =>
            t.Status == Domain.TalkManagement.TalkStatus.Accepted
        );
        var unscheduledAcceptedTalksCount = conference.Talks.Count(t =>
            t.Status == Domain.TalkManagement.TalkStatus.Accepted
            && (t.Slot == null || t.Room == null)
        );

        return new GetConferenceByIdDto
        {
            Id = conference.Id.Value.Value,
            Name = conference.Name.Value,
            StartDate = conference.ConferenceTime.Start,
            EndDate = conference.ConferenceTime.End,
            LocationName = conference.Location.Name.Value,
            Street = conference.Location.Address.Street,
            City = conference.Location.Address.City,
            State = conference.Location.Address.State,
            PostalCode = conference.Location.Address.PostalCode,
            Country = conference.Location.Address.Country,
            OrganizerId = conference.OrganizerId.Value.Value,
            Status = conference.Status.ToString(),
            TalkTypesCount = talkTypesCount,
            TalksCount = talksCount,
            AcceptedTalksCount = acceptedTalksCount,
            UnscheduledAcceptedTalksCount = unscheduledAcceptedTalksCount,
        };
    }

    private bool IsOrganizer(Domain.ConferenceManagement.Conference conference)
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
