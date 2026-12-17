using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkDetailsEdited;

public interface ITalkDetailsEditedEventHandler : IHandler<StoredEvent>;
