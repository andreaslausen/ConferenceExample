using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.CreateTalk;

public interface ICreateTalkCommandHandler
{
    Task<Result<Guid>> Handle(CreateTalkCommand command);
}
