using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRejected;

public interface ITalkSubmissionRejectedEventHandler : IHandler<StoredEvent>;
