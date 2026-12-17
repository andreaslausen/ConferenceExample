using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawnFromConference;

public interface ITalkWithdrawnFromConferenceEventHandler : IHandler<StoredEvent>;
