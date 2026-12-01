using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.EditTalk;

public interface IEditTalkCommandHandler
{
    Task<Result> Handle(EditTalkCommand command);
}
