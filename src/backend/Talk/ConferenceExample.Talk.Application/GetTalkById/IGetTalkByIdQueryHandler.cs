using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetTalkById;

public interface IGetTalkByIdQueryHandler : IHandler<GetTalkByIdQuery, Result<GetTalkByIdDto>>;
