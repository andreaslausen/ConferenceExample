using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.DefineTalkType;

public interface IDefineTalkTypeCommandHandler
    : IHandler<DefineTalkTypeCommand, Result<TalkTypeDefinedDto>>;
