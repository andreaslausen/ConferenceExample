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
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceExample.Talk.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTalkApplication(this IServiceCollection services)
    {
        // Command Handlers
        services.AddScoped<ICreateTalkCommandHandler, CreateTalkCommandHandler>();
        services.AddScoped<IEditTalkCommandHandler, EditTalkCommandHandler>();
        services.AddScoped<IDeleteTalkCommandHandler, DeleteTalkCommandHandler>();
        services.AddScoped<IInviteCoSpeakerCommandHandler, InviteCoSpeakerCommandHandler>();
        services.AddScoped<
            IAcceptCoSpeakerInvitationCommandHandler,
            AcceptCoSpeakerInvitationCommandHandler
        >();
        services.AddScoped<
            IDeclineCoSpeakerInvitationCommandHandler,
            DeclineCoSpeakerInvitationCommandHandler
        >();
        services.AddScoped<IRemoveCoSpeakerCommandHandler, RemoveCoSpeakerCommandHandler>();
        services.AddScoped<
            ISubmitTalkToConferenceCommandHandler,
            SubmitTalkToConferenceCommandHandler
        >();
        services.AddScoped<
            IWithdrawTalkSubmissionCommandHandler,
            WithdrawTalkSubmissionCommandHandler
        >();
        services.AddScoped<IMarkTalksSeenCommandHandler, MarkTalksSeenCommandHandler>();

        // Query Handlers
        services.AddScoped<IGetMyTalksQueryHandler, GetMyTalksQueryHandler>();
        services.AddScoped<IGetTalkByIdQueryHandler, GetTalkByIdQueryHandler>();
        services.AddScoped<IGetTalkSubmissionsQueryHandler, GetTalkSubmissionsQueryHandler>();
        services.AddScoped<IGetTalkNotificationsQueryHandler, GetTalkNotificationsQueryHandler>();
        services.AddScoped<
            IGetCoSpeakerInvitationsQueryHandler,
            GetCoSpeakerInvitationsQueryHandler
        >();

        // Services
        services.AddScoped<ICurrentSpeakerProvider, CurrentSpeakerProvider>();
        services.AddScoped<ITalkService, TalkService>();

        return services;
    }
}
