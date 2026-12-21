using ConferenceExample.API.Extensions;
using ConferenceExample.Authentication;
using ConferenceExample.Talk.Application;
using ConferenceExample.Talk.Application.CreateTalk;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetCoSpeakerInvitations;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkById;
using ConferenceExample.Talk.Application.GetTalkNotifications;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
using ConferenceExample.Talk.Application.InviteCoSpeaker;
using ConferenceExample.Talk.Application.MarkTalksSeen;
using ConferenceExample.Talk.Application.SubmitTalkToConference;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Controllers;

/// <summary>
/// A speaker's own talks. Talks live independently of any conference here; submitting one to a
/// conference is a separate action on an existing talk.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Tags("Talks")]
public class TalksController(ITalkService talkService) : ControllerBase
{
    [HttpPost(Name = "CreateTalk")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateTalk([FromBody] CreateTalkDto dto)
    {
        return (await talkService.CreateTalk(dto)).Match(talkId =>
            Created($"/api/talks/{talkId}", null)
        );
    }

    [HttpGet("{id:guid}", Name = "GetTalkById")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<GetTalkByIdDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetTalkByIdDto>> GetTalkById(Guid id)
    {
        return (await talkService.GetTalkById(id)).Match(talk => Ok(talk));
    }

    [HttpGet("my-talks", Name = "GetMyTalks")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<PagedResult<GetMyTalksDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<GetMyTalksDto>>> GetMyTalks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20
    )
    {
        return (await talkService.GetMyTalks(page, pageSize)).Match(talks =>
            Ok(new PagedResult<GetMyTalksDto>(talks.Items, talks.TotalCount, page, pageSize))
        );
    }

    /// <summary>
    /// What is new to the signed-in speaker: how many submissions of their talks (as owner or
    /// co-speaker) were decided or rescheduled since they last looked at the talk.
    /// </summary>
    [HttpGet("notifications", Name = "GetTalkNotifications")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<GetTalkNotificationsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetTalkNotificationsDto>> GetTalkNotifications()
    {
        return (await talkService.GetTalkNotifications()).Match(notifications => Ok(notifications));
    }

    /// <summary>
    /// Records that the signed-in speaker has looked at these talks (the page of their talks, or
    /// one talk), so what was decided or scheduled until now no longer counts as new. At most 100
    /// talks at once.
    /// </summary>
    [HttpPost("seen", Name = "MarkTalksSeen")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkTalksSeen([FromBody] MarkTalksSeenDto dto)
    {
        return (await talkService.MarkTalksSeen(dto)).Match(NoContent);
    }

    [HttpPut("{id:guid}", Name = "EditTalk")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EditTalk(Guid id, [FromBody] EditTalkDto dto)
    {
        return (await talkService.EditTalk(id, dto)).Match(NoContent);
    }

    [HttpDelete("{id:guid}", Name = "DeleteTalk")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTalk(Guid id)
    {
        return (await talkService.DeleteTalk(id)).Match(NoContent);
    }

    /// <summary>
    /// Invites another speaker to be a co-speaker. Only the talk's owner may do this. The speaker is
    /// a co-speaker only once they accept the invitation; until then they appear nowhere on the
    /// talk, in a submission or in the program. Pending invitations count towards the maximum of
    /// three co-speakers. Co-speakers can see the talk but not change, delete or submit it.
    /// </summary>
    [HttpPost("{id:guid}/co-speakers", Name = "InviteCoSpeaker")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> InviteCoSpeaker(Guid id, [FromBody] InviteCoSpeakerDto dto)
    {
        return (await talkService.InviteCoSpeaker(id, dto)).Match(NoContent);
    }

    /// <summary>
    /// The talks the signed-in speaker has been invited to co-speak and has not answered yet.
    /// </summary>
    [HttpGet("invitations", Name = "GetCoSpeakerInvitations")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<IReadOnlyList<GetCoSpeakerInvitationsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<
        ActionResult<IReadOnlyList<GetCoSpeakerInvitationsDto>>
    > GetCoSpeakerInvitations()
    {
        return (await talkService.GetCoSpeakerInvitations()).Match(invitations => Ok(invitations));
    }

    /// <summary>
    /// Accepts the signed-in speaker's invitation to co-speak the talk: they become a co-speaker.
    /// 404 for anyone who has no such invitation.
    /// </summary>
    [HttpPost("{id:guid}/invitation/accept", Name = "AcceptCoSpeakerInvitation")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcceptCoSpeakerInvitation(Guid id)
    {
        return (await talkService.AcceptCoSpeakerInvitation(id)).Match(NoContent);
    }

    /// <summary>
    /// Declines the signed-in speaker's invitation to co-speak the talk. 404 for anyone who has no
    /// such invitation.
    /// </summary>
    [HttpPost("{id:guid}/invitation/decline", Name = "DeclineCoSpeakerInvitation")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeclineCoSpeakerInvitation(Guid id)
    {
        return (await talkService.DeclineCoSpeakerInvitation(id)).Match(NoContent);
    }

    /// <summary>
    /// Takes a co-speaker off the talk, or withdraws an invitation that has not been answered yet.
    /// Only the talk's owner may do this.
    /// </summary>
    [HttpDelete("{id:guid}/co-speakers/{speakerId:guid}", Name = "RemoveCoSpeaker")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveCoSpeaker(Guid id, Guid speakerId)
    {
        return (await talkService.RemoveCoSpeaker(id, speakerId)).Match(NoContent);
    }

    /// <summary>
    /// Submits an existing talk to a conference. The conference decides asynchronously whether it
    /// takes the submission into review — poll the submission list for the outcome. A conference
    /// that is known to be past its call for speakers is refused right away (409), as is a talk
    /// that is already submitted there.
    /// </summary>
    [HttpPost("{id:guid}/submissions", Name = "SubmitTalkToConference")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitTalkToConference(
        Guid id,
        [FromBody] SubmitTalkToConferenceDto dto
    )
    {
        return (await talkService.SubmitTalkToConference(id, dto)).Match(() =>
            Accepted($"/api/talks/{id}/submissions")
        );
    }

    /// <summary>
    /// Asks for the talk's submission to one conference back; the talk itself stays. The conference
    /// answers asynchronously: the submission shows <c>withdrawalRequested</c> until it either
    /// disappears or, if the conference has accepted the talk in the meantime, stays. A submission
    /// already known to be accepted, or not yet confirmed by the conference, is refused right away
    /// (409). Only the talk's owner may do this.
    /// </summary>
    [HttpDelete("{id:guid}/submissions/{conferenceId:guid}", Name = "WithdrawTalkSubmission")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawTalkSubmission(Guid id, Guid conferenceId)
    {
        return (await talkService.WithdrawTalkSubmission(id, conferenceId)).Match(Accepted);
    }

    /// <summary>
    /// Where the talk was submitted and what came of it, with the time and room of an accepted talk
    /// and the organizer's reason for a rejection. The owner and the co-speakers can read it.
    /// </summary>
    [HttpGet("{id:guid}/submissions", Name = "GetTalkSubmissions")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<IReadOnlyList<GetTalkSubmissionsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<GetTalkSubmissionsDto>>> GetTalkSubmissions(
        Guid id
    )
    {
        return (await talkService.GetTalkSubmissions(id)).Match(submissions => Ok(submissions));
    }
}
