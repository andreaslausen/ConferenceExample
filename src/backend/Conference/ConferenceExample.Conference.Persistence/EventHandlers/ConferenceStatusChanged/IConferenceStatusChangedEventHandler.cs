using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceStatusChanged;

public interface IConferenceStatusChangedEventHandler : IHandler<StoredEvent>;
