using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RemoveTalkType;

public interface IRemoveTalkTypeCommandHandler
{
    Task<Result> Handle(RemoveTalkTypeCommand command);
}
