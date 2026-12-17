using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.MarkTalksSeen;

public interface IMarkTalksSeenCommandHandler : IHandler<MarkTalksSeenCommand, Result>;
