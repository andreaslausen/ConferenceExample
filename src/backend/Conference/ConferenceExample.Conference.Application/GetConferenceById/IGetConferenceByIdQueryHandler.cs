using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceById;

public interface IGetConferenceByIdQueryHandler
{
    Task<Result<GetConferenceByIdDto>> Handle(GetConferenceByIdQuery query);
}
