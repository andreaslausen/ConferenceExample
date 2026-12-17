using ConferenceExample.Talk.Application.AddCoSpeaker;
using ConferenceExample.Talk.Application.CreateTalk;
using ConferenceExample.Talk.Application.DeleteTalk;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkById;
using ConferenceExample.Talk.Application.GetTalkNotifications;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
using ConferenceExample.Talk.Application.MarkTalksSeen;
using ConferenceExample.Talk.Application.RemoveCoSpeaker;
using ConferenceExample.Talk.Application.SubmitTalkToConference;
using ConferenceExample.Talk.Application.WithdrawTalkSubmission;
using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ValueObjects;

namespace ConferenceExample.Talk.Application;

public class TalkService(
    ICreateTalkCommandHandler createTalkCommandHandler,
    IEditTalkCommandHandler editTalkCommandHandler,
    IDeleteTalkCommandHandler deleteTalkCommandHandler,
    IAddCoSpeakerCommandHandler addCoSpeakerCommandHandler,
    IRemoveCoSpeakerCommandHandler removeCoSpeakerCommandHandler,
    ISubmitTalkToConferenceCommandHandler submitTalkToConferenceCommandHandler,
    IWithdrawTalkSubmissionCommandHandler withdrawTalkSubmissionCommandHandler,
    IGetMyTalksQueryHandler getMyTalksQueryHandler,
    IGetTalkByIdQueryHandler getTalkByIdQueryHandler,
    IGetTalkSubmissionsQueryHandler getTalkSubmissionsQueryHandler,
    IGetTalkNotificationsQueryHandler getTalkNotificationsQueryHandler,
    IMarkTalksSeenCommandHandler markTalksSeenCommandHandler
) : ITalkService
{
    public async Task<Result<Guid>> CreateTalk(CreateTalkDto createTalkDto)
    {
        var command = new CreateTalkCommand(
            createTalkDto.Title,
            createTalkDto.Abstract,
            createTalkDto.Tags
        );

        return await createTalkCommandHandler.Handle(command);
    }

    public async Task<Result<(IReadOnlyList<GetMyTalksDto> Items, int TotalCount)>> GetMyTalks(
        int page,
        int pageSize
    )
    {
        var query = new GetMyTalksQuery(new PageRequest(page, pageSize));
        return await getMyTalksQueryHandler.Handle(query);
    }

    public async Task<Result<GetTalkByIdDto>> GetTalkById(Guid talkId)
    {
        var query = new GetTalkByIdQuery(talkId);
        return await getTalkByIdQueryHandler.Handle(query);
    }

    public async Task<Result> EditTalk(Guid talkId, EditTalkDto editTalkDto)
    {
        var command = new EditTalkCommand(
            talkId,
            editTalkDto.Title,
            editTalkDto.Abstract,
            editTalkDto.Tags
        );

        return await editTalkCommandHandler.Handle(command);
    }

    public async Task<Result> DeleteTalk(Guid talkId)
    {
        return await deleteTalkCommandHandler.Handle(new DeleteTalkCommand(talkId));
    }

    public async Task<Result> AddCoSpeaker(Guid talkId, AddCoSpeakerDto addCoSpeakerDto)
    {
        return await addCoSpeakerCommandHandler.Handle(
            new AddCoSpeakerCommand(talkId, addCoSpeakerDto.SpeakerId)
        );
    }

    public async Task<Result> RemoveCoSpeaker(Guid talkId, Guid coSpeakerId)
    {
        return await removeCoSpeakerCommandHandler.Handle(
            new RemoveCoSpeakerCommand(talkId, coSpeakerId)
        );
    }

    public async Task<Result> SubmitTalkToConference(
        Guid talkId,
        SubmitTalkToConferenceDto submitTalkDto
    )
    {
        var command = new SubmitTalkToConferenceCommand(
            talkId,
            submitTalkDto.ConferenceId,
            submitTalkDto.TalkTypeId
        );

        return await submitTalkToConferenceCommandHandler.Handle(command);
    }

    public async Task<Result> WithdrawTalkSubmission(Guid talkId, Guid conferenceId)
    {
        return await withdrawTalkSubmissionCommandHandler.Handle(
            new WithdrawTalkSubmissionCommand(talkId, conferenceId)
        );
    }

    public async Task<Result<IReadOnlyList<GetTalkSubmissionsDto>>> GetTalkSubmissions(Guid talkId)
    {
        return await getTalkSubmissionsQueryHandler.Handle(new GetTalkSubmissionsQuery(talkId));
    }

    public async Task<Result<GetTalkNotificationsDto>> GetTalkNotifications()
    {
        return await getTalkNotificationsQueryHandler.Handle(new GetTalkNotificationsQuery());
    }

    public async Task<Result> MarkTalksSeen(MarkTalksSeenDto markTalksSeenDto)
    {
        return await markTalksSeenCommandHandler.Handle(
            new MarkTalksSeenCommand(markTalksSeenDto.TalkIds)
        );
    }
}
