using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.DeleteConference;

public interface IDeleteConferenceCommandHandler : IHandler<DeleteConferenceCommand, Result>;
