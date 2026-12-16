using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmittedToConference;

public interface ITalkSubmittedToConferenceEventHandler : IHandler<StoredEvent>;
