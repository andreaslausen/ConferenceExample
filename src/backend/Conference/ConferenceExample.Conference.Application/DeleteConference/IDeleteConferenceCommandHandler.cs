using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.DeleteConference;

public interface IDeleteConferenceCommandHandler
{
    Task<Result> Handle(DeleteConferenceCommand command);
}
