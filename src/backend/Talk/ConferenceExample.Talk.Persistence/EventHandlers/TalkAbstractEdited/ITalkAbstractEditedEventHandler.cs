using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkAbstractEdited;

public interface ITalkAbstractEditedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
