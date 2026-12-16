using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.SubmitTalkToConference;

public interface ISubmitTalkToConferenceCommandHandler
    : IHandler<SubmitTalkToConferenceCommand, Result>;
