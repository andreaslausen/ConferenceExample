using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RenameConference;

public interface IRenameConferenceCommandHandler : IHandler<RenameConferenceCommand, Result>;
