using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.ScheduleTalk;

public interface IScheduleTalkCommandHandler
{
    Task<Result> Handle(ScheduleTalkCommand command);
}
