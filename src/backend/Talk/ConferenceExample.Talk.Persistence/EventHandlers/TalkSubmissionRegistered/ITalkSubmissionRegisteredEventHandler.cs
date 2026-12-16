using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRegistered;

public interface ITalkSubmissionRegisteredEventHandler : IHandler<StoredEvent>;
