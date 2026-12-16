using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkAbstractEdited;

public interface ITalkAbstractEditedEventHandler : IHandler<StoredEvent>;
