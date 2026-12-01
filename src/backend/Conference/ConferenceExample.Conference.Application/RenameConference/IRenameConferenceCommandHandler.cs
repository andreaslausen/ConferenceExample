using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RenameConference;

public interface IRenameConferenceCommandHandler
{
    Task<Result> Handle(RenameConferenceCommand command);
}
