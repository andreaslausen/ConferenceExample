using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkAccepted;

public interface ITalkAcceptedEventHandler : IHandler<StoredEvent>;
