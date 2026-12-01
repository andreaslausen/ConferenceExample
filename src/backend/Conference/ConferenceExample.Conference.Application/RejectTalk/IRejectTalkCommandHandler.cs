using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RejectTalk;

public interface IRejectTalkCommandHandler
{
    Task<Result> Handle(RejectTalkCommand command);
}
