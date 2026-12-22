using System.Text;
using ConferenceExample.API.Extensions;
using ConferenceExample.Authentication;
using ConferenceExample.Conference.Application;
using ConferenceExample.Conference.Application.AddRoom;
using ConferenceExample.Conference.Application.AddTimeSlot;
using ConferenceExample.Conference.Application.AssignTalkToRoom;
using ConferenceExample.Conference.Application.ChangeConferenceStatus;
using ConferenceExample.Conference.Application.CreateConference;
using ConferenceExample.Conference.Application.DefineTalkType;
using ConferenceExample.Conference.Application.GetAllConferences;
using ConferenceExample.Conference.Application.GetConferenceById;
using ConferenceExample.Conference.Application.GetConferenceProgram;
using ConferenceExample.Conference.Application.GetConferenceRooms;
using ConferenceExample.Conference.Application.GetConferenceSchedule;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using ConferenceExample.Conference.Application.GetConferenceTalkTypes;
using ConferenceExample.Conference.Application.GetConferenceTimeSlots;
using ConferenceExample.Conference.Application.GetMyConferences;
using ConferenceExample.Conference.Application.RejectTalk;
using ConferenceExample.Conference.Application.RenameConference;
using ConferenceExample.Conference.Application.ReviewTalk;
using ConferenceExample.Conference.Application.ScheduleTalk;
using ConferenceExample.Conference.Application.UpdateConferenceDetails;
using ConferenceExample.Conference.Application.UpdateRoom;
using ConferenceExample.Conference.Application.UpdateTalkType;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Conferences")]
public class ConferencesController(IConferenceService conferenceService) : ControllerBase
{
    [HttpGet(Name = "GetAllConferences")]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<GetAllConferencesDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<GetAllConferencesDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] ConferenceStatus? status = null,
        [FromQuery] bool acceptingSubmissions = false
    )
    {
        var (items, totalCount) = await conferenceService.GetAllConferences(
            page,
            pageSize,
            status,
            acceptingSubmissions
        );
        return Ok(new PagedResult<GetAllConferencesDto>(items, totalCount, page, pageSize));
    }

    [HttpGet("my", Name = "GetMyConferences")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<PagedResult<GetMyConferencesDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<GetMyConferencesDto>>> GetMyConferences(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20
    )
    {
        var (items, totalCount) = await conferenceService.GetMyConferences(page, pageSize);
        return Ok(new PagedResult<GetMyConferencesDto>(items, totalCount, page, pageSize));
    }

    [HttpGet("{id:guid}", Name = "GetConferenceById")]
    [AllowAnonymous]
    [ProducesResponseType<GetConferenceByIdDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetConferenceByIdDto>> GetById(Guid id)
    {
        return (await conferenceService.GetConferenceById(id)).Match(conference => Ok(conference));
    }

    [HttpPost(Name = "CreateConference")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<ConferenceCreatedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ConferenceCreatedDto>> CreateConference(
        [FromBody] CreateConferenceDto dto
    )
    {
        return (await conferenceService.CreateConference(dto)).Match(created =>
            Created($"/api/conferences/{created.Id}", created)
        );
    }

    [HttpDelete("{id:guid}", Name = "DeleteConference")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteConference(Guid id)
    {
        return (await conferenceService.DeleteConference(id)).Match(NoContent);
    }

    [HttpPut("{id:guid}/details", Name = "UpdateConferenceDetails")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateConferenceDetails(
        Guid id,
        [FromBody] UpdateConferenceDetailsDto dto
    )
    {
        return (await conferenceService.UpdateConferenceDetails(id, dto)).Match(NoContent);
    }

    [HttpPut("{id:guid}/name", Name = "RenameConference")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RenameConference(Guid id, [FromBody] RenameConferenceDto dto)
    {
        return (await conferenceService.RenameConference(id, dto)).Match(NoContent);
    }

    [HttpPut("{id:guid}/status", Name = "ChangeConferenceStatus")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangeConferenceStatus(
        Guid id,
        [FromBody] ChangeConferenceStatusDto dto
    )
    {
        return (await conferenceService.ChangeConferenceStatus(id, dto)).Match(NoContent);
    }

    [HttpGet("{id:guid}/schedule", Name = "GetConferenceSchedule")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<IReadOnlyList<GetConferenceScheduleDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<GetConferenceScheduleDto>>> GetConferenceSchedule(
        Guid id
    )
    {
        return (await conferenceService.GetConferenceSchedule(id)).Match(schedule => Ok(schedule));
    }

    [HttpGet("{id:guid}/talks", Name = "GetConferenceTalks")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<PagedResult<GetConferenceTalksDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<GetConferenceTalksDto>>> GetConferenceTalks(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] int? minRating = null,
        [FromQuery] string? sort = null
    )
    {
        return (
            await conferenceService.GetConferenceTalks(id, page, pageSize, status, minRating, sort)
        ).Match(talks =>
            Ok(
                new PagedResult<GetConferenceTalksDto>(
                    talks.Items,
                    talks.TotalCount,
                    page,
                    pageSize
                )
            )
        );
    }

    [HttpPut("{conferenceId:guid}/talks/{talkId:guid}/accept", Name = "AcceptTalk")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AcceptTalk(Guid conferenceId, Guid talkId)
    {
        return (await conferenceService.AcceptTalk(conferenceId, talkId)).Match(NoContent);
    }

    [HttpPut("{conferenceId:guid}/talks/{talkId:guid}/reject", Name = "RejectTalk")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectTalk(
        Guid conferenceId,
        Guid talkId,
        [FromBody] RejectTalkDto? dto = null
    )
    {
        return (await conferenceService.RejectTalk(conferenceId, talkId, dto)).Match(NoContent);
    }

    [HttpPut("{conferenceId:guid}/talks/{talkId:guid}/waitlist", Name = "WaitlistTalk")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WaitlistTalk(Guid conferenceId, Guid talkId)
    {
        return (await conferenceService.WaitlistTalk(conferenceId, talkId)).Match(NoContent);
    }

    [HttpPut("{conferenceId:guid}/talks/{talkId:guid}/review", Name = "ReviewTalk")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ReviewTalk(
        Guid conferenceId,
        Guid talkId,
        [FromBody] ReviewTalkDto dto
    )
    {
        return (await conferenceService.ReviewTalk(conferenceId, talkId, dto)).Match(NoContent);
    }

    [HttpPut("{conferenceId:guid}/talks/{talkId:guid}/schedule", Name = "ScheduleTalk")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ScheduleTalk(
        Guid conferenceId,
        Guid talkId,
        [FromBody] ScheduleTalkDto dto
    )
    {
        return (await conferenceService.ScheduleTalk(conferenceId, talkId, dto)).Match(NoContent);
    }

    [HttpDelete("{conferenceId:guid}/talks/{talkId:guid}/schedule", Name = "UnscheduleTalk")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UnscheduleTalk(Guid conferenceId, Guid talkId)
    {
        return (await conferenceService.UnscheduleTalk(conferenceId, talkId)).Match(NoContent);
    }

    [HttpPut("{conferenceId:guid}/talks/{talkId:guid}/room", Name = "AssignTalkToRoom")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AssignTalkToRoom(
        Guid conferenceId,
        Guid talkId,
        [FromBody] AssignTalkToRoomDto dto
    )
    {
        return (await conferenceService.AssignTalkToRoom(conferenceId, talkId, dto)).Match(
            NoContent
        );
    }

    [HttpGet("{id:guid}/talk-types", Name = "GetConferenceTalkTypes")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<GetConferenceTalkTypesDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<
        ActionResult<IReadOnlyList<GetConferenceTalkTypesDto>>
    > GetConferenceTalkTypes(Guid id)
    {
        return (await conferenceService.GetConferenceTalkTypes(id)).Match(talkTypes =>
            Ok(talkTypes)
        );
    }

    [HttpPost("{id:guid}/talk-types", Name = "DefineTalkType")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<TalkTypeDefinedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TalkTypeDefinedDto>> DefineTalkType(
        Guid id,
        [FromBody] DefineTalkTypeDto dto
    )
    {
        return (await conferenceService.DefineTalkType(id, dto)).Match(result =>
            Created($"/api/conferences/{id}/talk-types/{result.TalkTypeId}", result)
        );
    }

    [HttpGet("{id:guid}/program", Name = "GetConferenceProgram")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<GetConferenceProgramDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<GetConferenceProgramDto>>> GetConferenceProgram(
        Guid id
    )
    {
        return (await conferenceService.GetConferenceProgram(id)).Match(program => Ok(program));
    }

    [HttpGet("{id:guid}/program.ics", Name = "GetConferenceProgramCalendar")]
    [AllowAnonymous]
    [Produces("text/calendar")]
    [ProducesResponseType<string>(StatusCodes.Status200OK, "text/calendar")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetConferenceProgramCalendar(Guid id)
    {
        return (await conferenceService.GetConferenceProgramCalendar(id)).Match(calendar =>
            File(Encoding.UTF8.GetBytes(calendar), "text/calendar; charset=utf-8", "program.ics")
        );
    }

    [HttpGet("{id:guid}/rooms", Name = "GetConferenceRooms")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<IReadOnlyList<GetConferenceRoomsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<GetConferenceRoomsDto>>> GetConferenceRooms(
        Guid id
    )
    {
        return (await conferenceService.GetConferenceRooms(id)).Match(rooms => Ok(rooms));
    }

    [HttpPost("{id:guid}/rooms", Name = "AddRoom")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<RoomAddedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RoomAddedDto>> AddRoom(Guid id, [FromBody] AddRoomDto dto)
    {
        return (await conferenceService.AddRoom(id, dto)).Match(result =>
            Created($"/api/conferences/{id}/rooms/{result.RoomId}", result)
        );
    }

    [HttpPut("{conferenceId:guid}/rooms/{roomId:guid}", Name = "UpdateRoom")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRoom(
        Guid conferenceId,
        Guid roomId,
        [FromBody] UpdateRoomDto dto
    )
    {
        return (await conferenceService.UpdateRoom(conferenceId, roomId, dto)).Match(NoContent);
    }

    [HttpDelete("{conferenceId:guid}/rooms/{roomId:guid}", Name = "RemoveRoom")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveRoom(Guid conferenceId, Guid roomId)
    {
        return (await conferenceService.RemoveRoom(conferenceId, roomId)).Match(NoContent);
    }

    [HttpGet("{id:guid}/time-slots", Name = "GetConferenceTimeSlots")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<IReadOnlyList<GetConferenceTimeSlotsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<
        ActionResult<IReadOnlyList<GetConferenceTimeSlotsDto>>
    > GetConferenceTimeSlots(Guid id)
    {
        return (await conferenceService.GetConferenceTimeSlots(id)).Match(slots => Ok(slots));
    }

    [HttpPost("{id:guid}/time-slots", Name = "AddTimeSlot")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType<TimeSlotAddedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TimeSlotAddedDto>> AddTimeSlot(
        Guid id,
        [FromBody] AddTimeSlotDto dto
    )
    {
        return (await conferenceService.AddTimeSlot(id, dto)).Match(result =>
            Created($"/api/conferences/{id}/time-slots/{result.TimeSlotId}", result)
        );
    }

    [HttpDelete("{conferenceId:guid}/time-slots/{timeSlotId:guid}", Name = "RemoveTimeSlot")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoveTimeSlot(Guid conferenceId, Guid timeSlotId)
    {
        return (await conferenceService.RemoveTimeSlot(conferenceId, timeSlotId)).Match(NoContent);
    }

    [HttpPut("{conferenceId:guid}/talk-types/{talkTypeId:guid}", Name = "UpdateTalkType")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateTalkType(
        Guid conferenceId,
        Guid talkTypeId,
        [FromBody] UpdateTalkTypeDto dto
    )
    {
        return (await conferenceService.UpdateTalkType(conferenceId, talkTypeId, dto)).Match(
            NoContent
        );
    }

    [HttpDelete("{conferenceId:guid}/talk-types/{talkTypeId:guid}", Name = "RemoveTalkType")]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoveTalkType(Guid conferenceId, Guid talkTypeId)
    {
        return (await conferenceService.RemoveTalkType(conferenceId, talkTypeId)).Match(NoContent);
    }
}
