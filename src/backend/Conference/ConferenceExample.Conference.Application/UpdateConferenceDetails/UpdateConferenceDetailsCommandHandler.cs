using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.UpdateConferenceDetails;

public class UpdateConferenceDetailsCommandHandler(
    IConferenceRepository conferenceRepository,
    IConferenceNameLookup conferenceNameLookup,
    ICurrentUserService currentUserService,
    TimeProvider timeProvider
) : IUpdateConferenceDetailsCommandHandler
{
    public async Task<Result> Handle(UpdateConferenceDetailsCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.Id))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        // Check ownership: Only the organizer who created the conference can update it
        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        // 404, not 403: non-disclosure, see ADR-7 — a non-organizer must not learn that this
        // conference exists or who owns it.
        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.NotFound($"Conference with id {conference.Id.Value} not found.");
        }

        // The command replaces the details as a whole: omitted dates, description, website, notes
        // and deadline are removed, not kept.
        var name = new Text(command.Name);
        if (await conferenceNameLookup.IsTaken(conference.OrganizerId, name, conference.Id))
        {
            return ConferenceNames.AlreadyTaken(name);
        }

        conference.UpdateDetails(
            name,
            ConferenceDetailsMapper.ToTime(command.Start, command.End),
            ConferenceDetailsMapper.ToLocation(
                command.LocationName,
                command.Street,
                command.City,
                command.State,
                command.PostalCode,
                command.Country
            ),
            timeProvider.GetUtcNow(),
            ConferenceDetailsMapper.ToText(command.Description),
            ConferenceDetailsMapper.ToWebsite(command.Website),
            ConferenceDetailsMapper.ToText(command.SpeakerNotes),
            command.SubmissionDeadline
        );
        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
