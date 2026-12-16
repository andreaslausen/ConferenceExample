using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.RenameConference;

public class RenameConferenceCommandHandler(
    IConferenceRepository conferenceRepository,
    IConferenceNameLookup conferenceNameLookup,
    ICurrentUserService currentUserService
) : IRenameConferenceCommandHandler
{
    public async Task<Result> Handle(RenameConferenceCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.Id))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        // Check ownership: Only the organizer who created the conference can rename it
        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        // 404, not 403: non-disclosure, see ADR-7 — a non-organizer must not learn that this
        // conference exists or who owns it.
        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.NotFound($"Conference with id {conference.Id.Value} not found.");
        }

        var name = new Text(command.Name);
        if (await conferenceNameLookup.IsTaken(conference.OrganizerId, name, conference.Id))
        {
            return ConferenceNames.AlreadyTaken(name);
        }

        conference.Rename(name);
        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
