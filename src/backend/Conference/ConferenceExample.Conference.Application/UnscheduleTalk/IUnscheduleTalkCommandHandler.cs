using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.UnscheduleTalk;

public interface IUnscheduleTalkCommandHandler : IHandler<UnscheduleTalkCommand, Result>;
