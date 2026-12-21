using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSeenBySpeaker;

public interface ITalkSeenBySpeakerEventHandler : IHandler<StoredEvent>;
