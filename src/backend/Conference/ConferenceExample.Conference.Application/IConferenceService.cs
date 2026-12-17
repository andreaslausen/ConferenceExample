using ConferenceExample.Conference.Application.AcceptTalk;
using ConferenceExample.Conference.Application.AddRoom;
using ConferenceExample.Conference.Application.AddTimeSlot;
using ConferenceExample.Conference.Application.AssignTalkToRoom;
using ConferenceExample.Conference.Application.ChangeConferenceStatus;
using ConferenceExample.Conference.Application.CreateConference;
using ConferenceExample.Conference.Application.DefineTalkType;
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
using ConferenceExample.Conference.Application.RemoveTimeSlot;
using ConferenceExample.Conference.Application.RenameConference;
using ConferenceExample.Conference.Application.ReviewTalk;
using ConferenceExample.Conference.Application.ScheduleTalk;
using ConferenceExample.Conference.Application.UpdateConferenceDetails;
using ConferenceExample.Conference.Application.UpdateRoom;
using ConferenceExample.Conference.Application.UpdateTalkType;
using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;

namespace ConferenceExample.Conference.Application;

public interface IConferenceService
{
    Task<Result<ConferenceCreatedDto>> CreateConference(CreateConferenceDto createConferenceDto);
    Task<Result> RenameConference(Guid id, RenameConferenceDto dto);
    Task<Result> DeleteConference(Guid id);
    Task<Result> UpdateConferenceDetails(Guid id, UpdateConferenceDetailsDto dto);
    Task<Result> ChangeConferenceStatus(Guid id, ChangeConferenceStatusDto dto);
    Task<(IReadOnlyList<GetAllConferencesDto> Items, int TotalCount)> GetAllConferences(
        int page,
        int pageSize,
        ConferenceStatus? status = null,
        bool acceptingSubmissions = false
    );
    Task<(IReadOnlyList<GetMyConferencesDto> Items, int TotalCount)> GetMyConferences(
        int page,
        int pageSize
    );
    Task<Result<GetConferenceByIdDto>> GetConferenceById(Guid conferenceId);
    Task<Result<IReadOnlyList<GetConferenceScheduleDto>>> GetConferenceSchedule(Guid conferenceId);
    Task<Result<(IReadOnlyList<GetConferenceTalksDto> Items, int TotalCount)>> GetConferenceTalks(
        Guid conferenceId,
        int page,
        int pageSize,
        string? status = null,
        int? minRating = null,
        string? sort = null
    );
    Task<Result> AcceptTalk(Guid conferenceId, Guid talkId);
    Task<Result> RejectTalk(Guid conferenceId, Guid talkId, RejectTalkDto? dto);
    Task<Result> WaitlistTalk(Guid conferenceId, Guid talkId);
    Task<Result> ReviewTalk(Guid conferenceId, Guid talkId, ReviewTalkDto dto);
    Task<Result> ScheduleTalk(Guid conferenceId, Guid talkId, ScheduleTalkDto dto);
    Task<Result> AssignTalkToRoom(Guid conferenceId, Guid talkId, AssignTalkToRoomDto dto);
    Task<Result> UnscheduleTalk(Guid conferenceId, Guid talkId);
    Task<Result<TalkTypeDefinedDto>> DefineTalkType(Guid conferenceId, DefineTalkTypeDto dto);
    Task<Result> UpdateTalkType(Guid conferenceId, Guid talkTypeId, UpdateTalkTypeDto dto);
    Task<Result> RemoveTalkType(Guid conferenceId, Guid talkTypeId);
    Task<Result<IReadOnlyList<GetConferenceTalkTypesDto>>> GetConferenceTalkTypes(
        Guid conferenceId
    );
    Task<Result<IReadOnlyList<GetConferenceProgramDto>>> GetConferenceProgram(Guid conferenceId);
    Task<Result<string>> GetConferenceProgramCalendar(Guid conferenceId);
    Task<Result<RoomAddedDto>> AddRoom(Guid conferenceId, AddRoomDto dto);
    Task<Result> UpdateRoom(Guid conferenceId, Guid roomId, UpdateRoomDto dto);
    Task<Result> RemoveRoom(Guid conferenceId, Guid roomId);
    Task<Result<IReadOnlyList<GetConferenceRoomsDto>>> GetConferenceRooms(Guid conferenceId);
    Task<Result<TimeSlotAddedDto>> AddTimeSlot(Guid conferenceId, AddTimeSlotDto dto);
    Task<Result> RemoveTimeSlot(Guid conferenceId, Guid timeSlotId);
    Task<Result<IReadOnlyList<GetConferenceTimeSlotsDto>>> GetConferenceTimeSlots(
        Guid conferenceId
    );
}
