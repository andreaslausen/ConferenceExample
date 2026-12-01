using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AcceptTalk;

public interface IAcceptTalkCommandHandler
{
    Task<Result> Handle(AcceptTalkCommand command);
}
