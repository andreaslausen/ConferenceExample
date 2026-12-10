using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.DeleteTalk;

public interface IDeleteTalkCommandHandler
{
    Task<Result> Handle(DeleteTalkCommand command);
}
