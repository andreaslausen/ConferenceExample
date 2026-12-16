using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.AddTimeSlot;

public interface IAddTimeSlotCommandHandler
{
    Task<Result<TimeSlotAddedDto>> Handle(AddTimeSlotCommand command);
}
