using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionKept;

public interface ITalkSubmissionKeptEventHandler : IHandler<StoredEvent>;
