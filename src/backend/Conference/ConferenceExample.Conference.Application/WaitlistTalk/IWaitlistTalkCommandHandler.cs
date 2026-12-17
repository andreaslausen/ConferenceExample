using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.WaitlistTalk;

public interface IWaitlistTalkCommandHandler : IHandler<WaitlistTalkCommand, Result>;
