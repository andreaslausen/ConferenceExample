using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkSubmittedToConference;

public interface ITalkSubmittedToConferenceEventHandler : IHandler<StoredEvent>;
