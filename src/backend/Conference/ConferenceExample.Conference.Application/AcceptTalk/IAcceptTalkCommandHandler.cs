using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AcceptTalk;

public interface IAcceptTalkCommandHandler : IHandler<AcceptTalkCommand, Result>;
