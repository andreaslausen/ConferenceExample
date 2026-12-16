using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotAdded;

public interface ITimeSlotAddedEventHandler : IHandler<StoredEvent>;
