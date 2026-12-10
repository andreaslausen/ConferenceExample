using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.DefineTalkType;

public interface IDefineTalkTypeCommandHandler
{
    Task<Result<TalkTypeDefinedDto>> Handle(DefineTalkTypeCommand command);
}
