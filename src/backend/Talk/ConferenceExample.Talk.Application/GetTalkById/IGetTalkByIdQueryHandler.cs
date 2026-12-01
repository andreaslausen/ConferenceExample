using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetTalkById;

public interface IGetTalkByIdQueryHandler
{
    Task<Result<GetTalkByIdDto>> Handle(GetTalkByIdQuery query);
}
