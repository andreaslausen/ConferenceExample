using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionWithdrawn;

public interface ITalkSubmissionWithdrawnEventHandler : IHandler<StoredEvent>;
