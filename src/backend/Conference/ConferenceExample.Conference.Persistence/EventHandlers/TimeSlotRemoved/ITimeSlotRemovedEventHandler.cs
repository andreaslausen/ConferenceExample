using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotRemoved;

public interface ITimeSlotRemovedEventHandler : IHandler<StoredEvent>;
