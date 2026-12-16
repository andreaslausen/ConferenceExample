using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.CreateTalk;

public interface ICreateTalkCommandHandler : IHandler<CreateTalkCommand, Result<Guid>>;
