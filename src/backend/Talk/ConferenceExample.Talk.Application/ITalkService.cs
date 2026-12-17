using ConferenceExample.Talk.Application.AddCoSpeaker;
using ConferenceExample.Talk.Application.CreateTalk;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkById;
using ConferenceExample.Talk.Application.GetTalkNotifications;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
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
    Task<Result> AddCoSpeaker(Guid talkId, AddCoSpeakerDto addCoSpeakerDto);
    Task<Result> RemoveCoSpeaker(Guid talkId, Guid coSpeakerId);
    Task<Result> SubmitTalkToConference(Guid talkId, SubmitTalkToConferenceDto submitTalkDto);
    Task<Result> WithdrawTalkSubmission(Guid talkId, Guid conferenceId);
    Task<Result<IReadOnlyList<GetTalkSubmissionsDto>>> GetTalkSubmissions(Guid talkId);
    Task<Result<GetTalkNotificationsDto>> GetTalkNotifications();
    Task<Result> MarkTalksSeen(MarkTalksSeenDto markTalksSeenDto);
}
