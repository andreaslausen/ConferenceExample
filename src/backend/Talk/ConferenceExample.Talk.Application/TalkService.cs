using ConferenceExample.Talk.Application.AcceptCoSpeakerInvitation;
using ConferenceExample.Talk.Application.CreateTalk;
using ConferenceExample.Talk.Application.DeclineCoSpeakerInvitation;
using ConferenceExample.Talk.Application.DeleteTalk;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetCoSpeakerInvitations;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkById;
using ConferenceExample.Talk.Application.GetTalkNotifications;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
using ConferenceExample.Talk.Application.InviteCoSpeaker;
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
    IInviteCoSpeakerCommandHandler inviteCoSpeakerCommandHandler,
    IAcceptCoSpeakerInvitationCommandHandler acceptCoSpeakerInvitationCommandHandler,
    IDeclineCoSpeakerInvitationCommandHandler declineCoSpeakerInvitationCommandHandler,
    IGetCoSpeakerInvitationsQueryHandler getCoSpeakerInvitationsQueryHandler,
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
            createTalkDto.Tags,
            createTalkDto.Language,
            createTalkDto.Level,
            createTalkDto.OrganizerNotes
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
            editTalkDto.Tags,
            editTalkDto.Language,
            editTalkDto.Level,
            editTalkDto.OrganizerNotes
        );

        return await editTalkCommandHandler.Handle(command);
    }

    public async Task<Result> DeleteTalk(Guid talkId)
    {
        return await deleteTalkCommandHandler.Handle(new DeleteTalkCommand(talkId));
    }

    public async Task<Result> InviteCoSpeaker(Guid talkId, InviteCoSpeakerDto inviteCoSpeakerDto)
    {
        return await inviteCoSpeakerCommandHandler.Handle(
            new InviteCoSpeakerCommand(talkId, inviteCoSpeakerDto.SpeakerId)
        );
    }

    public async Task<Result<IReadOnlyList<GetCoSpeakerInvitationsDto>>> GetCoSpeakerInvitations()
    {
        return await getCoSpeakerInvitationsQueryHandler.Handle(new GetCoSpeakerInvitationsQuery());
    }

    public async Task<Result> AcceptCoSpeakerInvitation(Guid talkId)
    {
        return await acceptCoSpeakerInvitationCommandHandler.Handle(
            new AcceptCoSpeakerInvitationCommand(talkId)
        );
    }

    public async Task<Result> DeclineCoSpeakerInvitation(Guid talkId)
    {
        return await declineCoSpeakerInvitationCommandHandler.Handle(
            new DeclineCoSpeakerInvitationCommand(talkId)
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
