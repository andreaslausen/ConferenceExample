using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkWithdrawnFromConference;

public interface ITalkWithdrawnFromConferenceEventHandler : IHandler<StoredEvent>;
