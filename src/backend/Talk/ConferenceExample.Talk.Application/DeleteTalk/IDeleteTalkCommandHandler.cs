using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.DeleteTalk;

public interface IDeleteTalkCommandHandler : IHandler<DeleteTalkCommand, Result>;
