using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkTitleEdited;

public interface ITalkTitleEditedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
