using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AddTimeSlot;

public interface IAddTimeSlotCommandHandler
    : IHandler<AddTimeSlotCommand, Result<TimeSlotAddedDto>>;
