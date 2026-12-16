using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceById;

public interface IGetConferenceByIdQueryHandler
    : IHandler<GetConferenceByIdQuery, Result<GetConferenceByIdDto>>;
