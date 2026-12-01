using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.UpdateConferenceDetails;

public interface IUpdateConferenceDetailsCommandHandler
{
    Task<Result> Handle(UpdateConferenceDetailsCommand command);
}
