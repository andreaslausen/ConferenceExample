using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.RemoveTimeSlot;

public interface IRemoveTimeSlotCommandHandler
{
    Task<Result> Handle(RemoveTimeSlotCommand command);
}
