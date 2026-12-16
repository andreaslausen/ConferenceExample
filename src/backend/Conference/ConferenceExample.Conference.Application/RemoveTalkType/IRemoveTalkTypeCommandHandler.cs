using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RemoveTalkType;

public interface IRemoveTalkTypeCommandHandler : IHandler<RemoveTalkTypeCommand, Result>;
