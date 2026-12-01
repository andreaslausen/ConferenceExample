using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.ChangeConferenceStatus;

public interface IChangeConferenceStatusCommandHandler
{
    Task<Result> Handle(ChangeConferenceStatusCommand command);
}
