using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

namespace ConferenceExample.Conference.Application.CreateConference;

public class CreateConferenceCommandHandler(
    IConferenceRepository conferenceRepository,
    IConferenceNameLookup conferenceNameLookup,
    ICurrentUserService currentUserService,
    TimeProvider timeProvider
) : ICreateConferenceCommandHandler
{
    public async Task<Result<ConferenceCreatedDto>> Handle(CreateConferenceCommand command)
    {
        var currentUserId = currentUserService.GetCurrentUserId();
        var organizerId = new OrganizerId(new GuidV7(currentUserId));

        var name = new Text(command.Name);
        if (await conferenceNameLookup.IsTaken(organizerId, name))
        {
            return ConferenceNames.AlreadyTaken(name);
        }

        var conference = ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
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
            organizerId,
            timeProvider.GetUtcNow(),
            ConferenceDetailsMapper.ToText(command.Description),
            ConferenceDetailsMapper.ToWebsite(command.Website),
            ConferenceDetailsMapper.ToText(command.SpeakerNotes),
            command.SubmissionDeadline
        );

        await conferenceRepository.Save(conference);

        return new ConferenceCreatedDto(
            conference.Id.Value,
            conference.Name.Value,
            conference.ConferenceTime?.Start,
            conference.ConferenceTime?.End,
            conference.Location.Name?.Value
        );
    }
}
