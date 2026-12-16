using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.ScheduleTalk;

public interface IScheduleTalkCommandHandler : IHandler<ScheduleTalkCommand, Result>;
