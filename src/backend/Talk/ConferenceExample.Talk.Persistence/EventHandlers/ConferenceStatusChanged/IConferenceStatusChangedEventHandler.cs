using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceStatusChanged;

public interface IConferenceStatusChangedEventHandler : IHandler<StoredEvent>;
