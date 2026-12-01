using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.SubmitTalkToConference;

public interface ISubmitTalkToConferenceCommandHandler
{
    Task<Result> Handle(SubmitTalkToConferenceCommand command);
}
