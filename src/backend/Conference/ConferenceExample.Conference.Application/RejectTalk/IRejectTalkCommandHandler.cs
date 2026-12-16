using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RejectTalk;

public interface IRejectTalkCommandHandler : IHandler<RejectTalkCommand, Result>;
