using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerAdded;

public interface ICoSpeakerAddedEventHandler : IHandler<StoredEvent>;
