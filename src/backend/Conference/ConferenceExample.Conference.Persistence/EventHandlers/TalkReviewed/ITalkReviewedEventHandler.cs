using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkReviewed;

public interface ITalkReviewedEventHandler : IHandler<StoredEvent>;
