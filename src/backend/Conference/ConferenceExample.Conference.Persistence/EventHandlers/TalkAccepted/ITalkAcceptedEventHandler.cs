using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkAccepted;

public interface ITalkAcceptedEventHandler : IHandler<StoredEvent>;
