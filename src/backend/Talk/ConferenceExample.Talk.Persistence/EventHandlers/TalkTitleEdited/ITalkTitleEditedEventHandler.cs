using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkTitleEdited;

public interface ITalkTitleEditedEventHandler : IHandler<StoredEvent>;
