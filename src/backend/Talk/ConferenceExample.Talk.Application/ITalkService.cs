using ConferenceExample.Talk.Application.AcceptCoSpeakerInvitation;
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
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application;

public interface ITalkService
{
    Task<Result<Guid>> CreateTalk(CreateTalkDto createTalkDto);
    Task<Result<(IReadOnlyList<GetMyTalksDto> Items, int TotalCount)>> GetMyTalks(
        int page,
        int pageSize
    );
    Task<Result<GetTalkByIdDto>> GetTalkById(Guid talkId);
    Task<Result> EditTalk(Guid talkId, EditTalkDto editTalkDto);
    Task<Result> DeleteTalk(Guid talkId);
    Task<Result> InviteCoSpeaker(Guid talkId, InviteCoSpeakerDto inviteCoSpeakerDto);
    Task<Result<IReadOnlyList<GetCoSpeakerInvitationsDto>>> GetCoSpeakerInvitations();
    Task<Result> AcceptCoSpeakerInvitation(Guid talkId);
    Task<Result> DeclineCoSpeakerInvitation(Guid talkId);
    Task<Result> RemoveCoSpeaker(Guid talkId, Guid coSpeakerId);
    Task<Result> SubmitTalkToConference(Guid talkId, SubmitTalkToConferenceDto submitTalkDto);
    Task<Result> WithdrawTalkSubmission(Guid talkId, Guid conferenceId);
    Task<Result<IReadOnlyList<GetTalkSubmissionsDto>>> GetTalkSubmissions(Guid talkId);
    Task<Result<GetTalkNotificationsDto>> GetTalkNotifications();
    Task<Result> MarkTalksSeen(MarkTalksSeenDto markTalksSeenDto);
}
