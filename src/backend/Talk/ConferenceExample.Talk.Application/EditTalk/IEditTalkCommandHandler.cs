using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.EditTalk;

public interface IEditTalkCommandHandler : IHandler<EditTalkCommand, Result>;
