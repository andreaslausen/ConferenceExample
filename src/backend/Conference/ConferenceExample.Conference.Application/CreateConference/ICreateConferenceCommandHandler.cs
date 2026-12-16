using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.CreateConference;

public interface ICreateConferenceCommandHandler
    : IHandler<CreateConferenceCommand, Result<ConferenceCreatedDto>>;
