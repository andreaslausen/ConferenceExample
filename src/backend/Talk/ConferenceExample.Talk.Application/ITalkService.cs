using ConferenceExample.Talk.Application.CreateTalk;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkById;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
using ConferenceExample.Talk.Application.SubmitTalkToConference;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application;

public interface ITalkService
{
    Task<Guid> CreateTalk(CreateTalkDto createTalkDto);
    Task<(IReadOnlyList<GetMyTalksDto> Items, int TotalCount)> GetMyTalks(int page, int pageSize);
    Task<GetTalkByIdDto?> GetTalkById(Guid talkId);
    Task<Result> EditTalk(Guid talkId, EditTalkDto editTalkDto);
    Task<Result> DeleteTalk(Guid talkId);
    Task<Result> SubmitTalkToConference(Guid talkId, SubmitTalkToConferenceDto submitTalkDto);
    Task<IReadOnlyList<GetTalkSubmissionsDto>?> GetTalkSubmissions(Guid talkId);
}
