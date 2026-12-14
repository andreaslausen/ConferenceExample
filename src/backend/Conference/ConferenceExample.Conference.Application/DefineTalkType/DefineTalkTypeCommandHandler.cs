using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.DefineTalkType;

public class DefineTalkTypeCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IDefineTalkTypeCommandHandler
{
    public async Task<Result<TalkTypeDefinedDto>> Handle(DefineTalkTypeCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        // Check ownership: Only the organizer who created the conference can define talk types
        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        // 404, not 403: non-disclosure, see ADR-7 — a non-organizer must not learn that this
        // conference exists or who owns it.
        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.NotFound($"Conference with id {conference.Id.Value} not found.");
        }

        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text(command.Name), command.DurationInMinutes);

        await conferenceRepository.Save(conference);

        return new TalkTypeDefinedDto(talkTypeId.Value, command.Name, command.DurationInMinutes);
    }
}
