using ConferenceExample.Conference.Application.AcceptTalk;
using ConferenceExample.Conference.Application.AddRoom;
using ConferenceExample.Conference.Application.AddTimeSlot;
using ConferenceExample.Conference.Application.AssignTalkToRoom;
using ConferenceExample.Conference.Application.ChangeConferenceStatus;
using ConferenceExample.Conference.Application.CreateConference;
using ConferenceExample.Conference.Application.DefineTalkType;
using ConferenceExample.Conference.Application.DeleteConference;
using ConferenceExample.Conference.Application.GetAllConferences;
using ConferenceExample.Conference.Application.GetConferenceById;
using ConferenceExample.Conference.Application.GetConferenceProgram;
using ConferenceExample.Conference.Application.GetConferenceProgramCalendar;
using ConferenceExample.Conference.Application.GetConferenceRooms;
using ConferenceExample.Conference.Application.GetConferenceSchedule;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using ConferenceExample.Conference.Application.GetConferenceTalkTypes;
using ConferenceExample.Conference.Application.GetConferenceTimeSlots;
using ConferenceExample.Conference.Application.GetMyConferences;
using ConferenceExample.Conference.Application.RejectTalk;
using ConferenceExample.Conference.Application.RemoveRoom;
using ConferenceExample.Conference.Application.RemoveTalkType;
using ConferenceExample.Conference.Application.RemoveTimeSlot;
using ConferenceExample.Conference.Application.RenameConference;
using ConferenceExample.Conference.Application.ReviewTalk;
using ConferenceExample.Conference.Application.ScheduleTalk;
using ConferenceExample.Conference.Application.UnscheduleTalk;
using ConferenceExample.Conference.Application.UpdateConferenceDetails;
using ConferenceExample.Conference.Application.UpdateRoom;
using ConferenceExample.Conference.Application.UpdateTalkType;
using ConferenceExample.Conference.Application.WaitlistTalk;
using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Application;

public class ConferenceService(
    ICreateConferenceCommandHandler createConferenceCommandHandler,
    IRenameConferenceCommandHandler renameConferenceCommandHandler,
    IDeleteConferenceCommandHandler deleteConferenceCommandHandler,
    IUpdateConferenceDetailsCommandHandler updateConferenceDetailsCommandHandler,
    IChangeConferenceStatusCommandHandler changeConferenceStatusCommandHandler,
    IGetAllConferencesQueryHandler getAllConferencesQueryHandler,
    IGetMyConferencesQueryHandler getMyConferencesQueryHandler,
    IGetConferenceByIdQueryHandler getConferenceByIdQueryHandler,
    IGetConferenceScheduleQueryHandler getConferenceScheduleQueryHandler,
    IGetConferenceTalksQueryHandler getConferenceTalksQueryHandler,
    IAcceptTalkCommandHandler acceptTalkCommandHandler,
    IRejectTalkCommandHandler rejectTalkCommandHandler,
    IWaitlistTalkCommandHandler waitlistTalkCommandHandler,
    IReviewTalkCommandHandler reviewTalkCommandHandler,
    IScheduleTalkCommandHandler scheduleTalkCommandHandler,
    IAssignTalkToRoomCommandHandler assignTalkToRoomCommandHandler,
    IUnscheduleTalkCommandHandler unscheduleTalkCommandHandler,
    IDefineTalkTypeCommandHandler defineTalkTypeCommandHandler,
    IUpdateTalkTypeCommandHandler updateTalkTypeCommandHandler,
    IRemoveTalkTypeCommandHandler removeTalkTypeCommandHandler,
    IGetConferenceTalkTypesQueryHandler getConferenceTalkTypesQueryHandler,
    IGetConferenceProgramQueryHandler getConferenceProgramQueryHandler,
    IGetConferenceProgramCalendarQueryHandler getConferenceProgramCalendarQueryHandler,
    IAddRoomCommandHandler addRoomCommandHandler,
    IUpdateRoomCommandHandler updateRoomCommandHandler,
    IRemoveRoomCommandHandler removeRoomCommandHandler,
    IGetConferenceRoomsQueryHandler getConferenceRoomsQueryHandler,
    IAddTimeSlotCommandHandler addTimeSlotCommandHandler,
    IRemoveTimeSlotCommandHandler removeTimeSlotCommandHandler,
    IGetConferenceTimeSlotsQueryHandler getConferenceTimeSlotsQueryHandler
) : IConferenceService
{
    public async Task<Result<ConferenceCreatedDto>> CreateConference(CreateConferenceDto dto)
    {
        var command = new CreateConferenceCommand(
            dto.Name,
            dto.Start,
            dto.End,
            dto.LocationName,
            dto.Street,
            dto.City,
            dto.State,
            dto.PostalCode,
            dto.Country,
            dto.Description,
            dto.Website,
            dto.SpeakerNotes,
            dto.SubmissionDeadline
        );

        return await createConferenceCommandHandler.Handle(command);
    }

    public async Task<Result> RenameConference(Guid id, RenameConferenceDto dto)
    {
        var command = new RenameConferenceCommand(id, dto.Name);
        return await renameConferenceCommandHandler.Handle(command);
    }

    public async Task<Result> DeleteConference(Guid id)
    {
        var command = new DeleteConferenceCommand(id);
        return await deleteConferenceCommandHandler.Handle(command);
    }

    public async Task<Result> UpdateConferenceDetails(Guid id, UpdateConferenceDetailsDto dto)
    {
        var command = new UpdateConferenceDetailsCommand(
            id,
            dto.Name,
            dto.Start,
            dto.End,
            dto.LocationName,
            dto.Street,
            dto.City,
            dto.State,
            dto.PostalCode,
            dto.Country,
            dto.Description,
            dto.Website,
            dto.SpeakerNotes,
            dto.SubmissionDeadline
        );
        return await updateConferenceDetailsCommandHandler.Handle(command);
    }

    public async Task<Result> ChangeConferenceStatus(Guid id, ChangeConferenceStatusDto dto)
    {
        var command = new ChangeConferenceStatusCommand(id, dto.Status);
        return await changeConferenceStatusCommandHandler.Handle(command);
    }

    public async Task<(
        IReadOnlyList<GetAllConferencesDto> Items,
        int TotalCount
    )> GetAllConferences(
        int page,
        int pageSize,
        ConferenceStatus? status = null,
        bool acceptingSubmissions = false
    )
    {
        var query = new GetAllConferencesQuery(
            new PageRequest(page, pageSize),
            status,
            acceptingSubmissions
        );
        return await getAllConferencesQueryHandler.Handle(query);
    }

    public async Task<(IReadOnlyList<GetMyConferencesDto> Items, int TotalCount)> GetMyConferences(
        int page,
        int pageSize
    )
    {
        var query = new GetMyConferencesQuery(new PageRequest(page, pageSize));
        return await getMyConferencesQueryHandler.Handle(query);
    }

    public async Task<Result<GetConferenceByIdDto>> GetConferenceById(Guid conferenceId)
    {
        var query = new GetConferenceByIdQuery(conferenceId);
        return await getConferenceByIdQueryHandler.Handle(query);
    }

    public async Task<Result<IReadOnlyList<GetConferenceScheduleDto>>> GetConferenceSchedule(
        Guid conferenceId
    )
    {
        var query = new GetConferenceScheduleQuery(conferenceId);
        return await getConferenceScheduleQueryHandler.Handle(query);
    }

    public async Task<
        Result<(IReadOnlyList<GetConferenceTalksDto> Items, int TotalCount)>
    > GetConferenceTalks(
        Guid conferenceId,
        int page,
        int pageSize,
        string? status = null,
        int? minRating = null,
        string? sort = null
    )
    {
        var query = new GetConferenceTalksQuery(
            conferenceId,
            new PageRequest(page, pageSize),
            status,
            minRating,
            sort
        );
        return await getConferenceTalksQueryHandler.Handle(query);
    }

    public async Task<Result> AcceptTalk(Guid conferenceId, Guid talkId)
    {
        var command = new AcceptTalkCommand(conferenceId, talkId);
        return await acceptTalkCommandHandler.Handle(command);
    }

    public async Task<Result> RejectTalk(Guid conferenceId, Guid talkId, RejectTalkDto? dto)
    {
        var command = new RejectTalkCommand(conferenceId, talkId, dto?.Reason);
        return await rejectTalkCommandHandler.Handle(command);
    }

    public async Task<Result> WaitlistTalk(Guid conferenceId, Guid talkId)
    {
        var command = new WaitlistTalkCommand(conferenceId, talkId);
        return await waitlistTalkCommandHandler.Handle(command);
    }

    public async Task<Result> ReviewTalk(Guid conferenceId, Guid talkId, ReviewTalkDto dto)
    {
        var command = new ReviewTalkCommand(conferenceId, talkId, dto.Rating, dto.Comment);
        return await reviewTalkCommandHandler.Handle(command);
    }

    public async Task<Result> ScheduleTalk(Guid conferenceId, Guid talkId, ScheduleTalkDto dto)
    {
        var command = new ScheduleTalkCommand(conferenceId, talkId, dto.Start, dto.End, dto.RoomId);
        return await scheduleTalkCommandHandler.Handle(command);
    }

    public async Task<Result> UnscheduleTalk(Guid conferenceId, Guid talkId)
    {
        var command = new UnscheduleTalkCommand(conferenceId, talkId);
        return await unscheduleTalkCommandHandler.Handle(command);
    }

    public async Task<Result> AssignTalkToRoom(
        Guid conferenceId,
        Guid talkId,
        AssignTalkToRoomDto dto
    )
    {
        var command = new AssignTalkToRoomCommand(conferenceId, talkId, dto.RoomId);
        return await assignTalkToRoomCommandHandler.Handle(command);
    }

    public async Task<Result<TalkTypeDefinedDto>> DefineTalkType(
        Guid conferenceId,
        DefineTalkTypeDto dto
    )
    {
        var command = new DefineTalkTypeCommand(conferenceId, dto.Name, dto.DurationInMinutes);
        return await defineTalkTypeCommandHandler.Handle(command);
    }

    public async Task<Result> UpdateTalkType(
        Guid conferenceId,
        Guid talkTypeId,
        UpdateTalkTypeDto dto
    )
    {
        var command = new UpdateTalkTypeCommand(
            conferenceId,
            talkTypeId,
            dto.Name,
            dto.DurationInMinutes
        );
        return await updateTalkTypeCommandHandler.Handle(command);
    }

    public async Task<Result> RemoveTalkType(Guid conferenceId, Guid talkTypeId)
    {
        var command = new RemoveTalkTypeCommand(conferenceId, talkTypeId);
        return await removeTalkTypeCommandHandler.Handle(command);
    }

    public async Task<Result<IReadOnlyList<GetConferenceTalkTypesDto>>> GetConferenceTalkTypes(
        Guid conferenceId
    )
    {
        var query = new GetConferenceTalkTypesQuery(conferenceId);
        return await getConferenceTalkTypesQueryHandler.Handle(query);
    }

    public async Task<Result<IReadOnlyList<GetConferenceProgramDto>>> GetConferenceProgram(
        Guid conferenceId
    )
    {
        var query = new GetConferenceProgramQuery(conferenceId);
        return await getConferenceProgramQueryHandler.Handle(query);
    }

    public async Task<Result<string>> GetConferenceProgramCalendar(Guid conferenceId)
    {
        var query = new GetConferenceProgramCalendarQuery(conferenceId);
        return await getConferenceProgramCalendarQueryHandler.Handle(query);
    }

    public async Task<Result<RoomAddedDto>> AddRoom(Guid conferenceId, AddRoomDto dto)
    {
        var command = new AddRoomCommand(conferenceId, dto.Name, dto.Capacity);
        return await addRoomCommandHandler.Handle(command);
    }

    public async Task<Result> UpdateRoom(Guid conferenceId, Guid roomId, UpdateRoomDto dto)
    {
        var command = new UpdateRoomCommand(conferenceId, roomId, dto.Name, dto.Capacity);
        return await updateRoomCommandHandler.Handle(command);
    }

    public async Task<Result> RemoveRoom(Guid conferenceId, Guid roomId)
    {
        var command = new RemoveRoomCommand(conferenceId, roomId);
        return await removeRoomCommandHandler.Handle(command);
    }

    public async Task<Result<IReadOnlyList<GetConferenceRoomsDto>>> GetConferenceRooms(
        Guid conferenceId
    )
    {
        var query = new GetConferenceRoomsQuery(conferenceId);
        return await getConferenceRoomsQueryHandler.Handle(query);
    }

    public async Task<Result<TimeSlotAddedDto>> AddTimeSlot(Guid conferenceId, AddTimeSlotDto dto)
    {
        var command = new AddTimeSlotCommand(conferenceId, dto.Start, dto.End);
        return await addTimeSlotCommandHandler.Handle(command);
    }

    public async Task<Result> RemoveTimeSlot(Guid conferenceId, Guid timeSlotId)
    {
        var command = new RemoveTimeSlotCommand(conferenceId, timeSlotId);
        return await removeTimeSlotCommandHandler.Handle(command);
    }

    public async Task<Result<IReadOnlyList<GetConferenceTimeSlotsDto>>> GetConferenceTimeSlots(
        Guid conferenceId
    )
    {
        var query = new GetConferenceTimeSlotsQuery(conferenceId);
        return await getConferenceTimeSlotsQueryHandler.Handle(query);
    }
}
