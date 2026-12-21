using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.EventHandlers;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceCreated;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceDetailsUpdated;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceRenamed;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceStatusChanged;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerAdded;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationDeclined;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationWithdrawn;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvited;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerRemoved;
using ConferenceExample.Talk.Persistence.EventHandlers.SpeakerProfileCreated;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkAbstractEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkAccepted;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkAssignedToRoom;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkCreated;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkDeleted;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkDetailsEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkRejected;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkScheduled;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSeenBySpeaker;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionKept;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRegistered;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRejected;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionWithdrawn;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmittedToConference;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTagAdded;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTagRemoved;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTitleEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkUnscheduled;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWaitlisted;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRefused;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRequested;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawnFromConference;
using ConferenceExample.Talk.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConferenceExample.Talk.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTalkPersistence(this IServiceCollection services)
    {
        services.TryAddSingleton<ITalkEventStore, TalkEventStore>();

        // Talk Aggregate Repository
        services.AddScoped<ITalkRepository, TalkRepository>();

        // Talk Read Model Repository
        services.AddScoped<MongoDbTalkReadModelRepository>();
        services.AddScoped<ITalkDocumentRepository>(sp =>
            sp.GetRequiredService<MongoDbTalkReadModelRepository>()
        );
        services.AddScoped<ITalkReadModelRepository>(sp =>
            sp.GetRequiredService<MongoDbTalkReadModelRepository>()
        );

        // Submission Read Model Repository
        services.AddScoped<MongoDbTalkSubmissionReadModelRepository>();
        services.AddScoped<ITalkSubmissionDocumentRepository>(sp =>
            sp.GetRequiredService<MongoDbTalkSubmissionReadModelRepository>()
        );
        services.AddScoped<ITalkSubmissionReadModelRepository>(sp =>
            sp.GetRequiredService<MongoDbTalkSubmissionReadModelRepository>()
        );

        // What each speaker has already seen of their talks
        services.AddScoped<MongoDbTalkSeenReadModelRepository>();
        services.AddScoped<ITalkSeenDocumentRepository>(sp =>
            sp.GetRequiredService<MongoDbTalkSeenReadModelRepository>()
        );
        services.AddScoped<ITalkSeenReadModelRepository>(sp =>
            sp.GetRequiredService<MongoDbTalkSeenReadModelRepository>()
        );

        // Cross-BC projections (Speaker BC, Conference BC)
        services.AddScoped<MongoDbSpeakerReplica>();
        services.AddScoped<ISpeakerReplicaDocumentRepository>(sp =>
            sp.GetRequiredService<MongoDbSpeakerReplica>()
        );
        services.AddScoped<ISpeakerReplica>(sp => sp.GetRequiredService<MongoDbSpeakerReplica>());

        services.AddScoped<MongoDbConferenceReplica>();
        services.AddScoped<IConferenceDocumentRepository>(sp =>
            sp.GetRequiredService<MongoDbConferenceReplica>()
        );
        services.AddScoped<IConferenceReplica>(sp =>
            sp.GetRequiredService<MongoDbConferenceReplica>()
        );

        services.AddScoped<ISubmissionWindowReplica>(sp =>
            sp.GetRequiredService<MongoDbConferenceReplica>()
        );

        services.AddScoped<ISubmissionOutcomeReplica, MongoDbSubmissionOutcomeReplica>();

        // Event Handlers (one per event)
        services.AddScoped<ITalkCreatedEventHandler, TalkCreatedEventHandler>();
        services.AddScoped<ITalkTitleEditedEventHandler, TalkTitleEditedEventHandler>();
        services.AddScoped<ITalkAbstractEditedEventHandler, TalkAbstractEditedEventHandler>();
        services.AddScoped<ITalkTagAddedEventHandler, TalkTagAddedEventHandler>();
        services.AddScoped<ITalkTagRemovedEventHandler, TalkTagRemovedEventHandler>();
        services.AddScoped<ICoSpeakerAddedEventHandler, CoSpeakerAddedEventHandler>();
        services.AddScoped<ICoSpeakerInvitedEventHandler, CoSpeakerInvitedEventHandler>();
        services.AddScoped<
            ICoSpeakerInvitationDeclinedEventHandler,
            CoSpeakerInvitationDeclinedEventHandler
        >();
        services.AddScoped<
            ICoSpeakerInvitationWithdrawnEventHandler,
            CoSpeakerInvitationWithdrawnEventHandler
        >();
        services.AddScoped<ICoSpeakerRemovedEventHandler, CoSpeakerRemovedEventHandler>();
        services.AddScoped<ITalkDetailsEditedEventHandler, TalkDetailsEditedEventHandler>();
        services.AddScoped<ITalkDeletedEventHandler, TalkDeletedEventHandler>();
        services.AddScoped<ITalkSeenBySpeakerEventHandler, TalkSeenBySpeakerEventHandler>();
        services.AddScoped<
            ITalkSubmittedToConferenceEventHandler,
            TalkSubmittedToConferenceEventHandler
        >();
        services.AddScoped<
            ITalkWithdrawnFromConferenceEventHandler,
            TalkWithdrawnFromConferenceEventHandler
        >();
        services.AddScoped<
            ITalkSubmissionRegisteredEventHandler,
            TalkSubmissionRegisteredEventHandler
        >();
        services.AddScoped<
            ITalkSubmissionRejectedEventHandler,
            TalkSubmissionRejectedEventHandler
        >();
        services.AddScoped<ITalkAcceptedEventHandler, TalkAcceptedEventHandler>();
        services.AddScoped<ITalkRejectedEventHandler, TalkRejectedEventHandler>();
        services.AddScoped<ITalkWaitlistedEventHandler, TalkWaitlistedEventHandler>();
        services.AddScoped<ITalkScheduledEventHandler, TalkScheduledEventHandler>();
        services.AddScoped<ITalkAssignedToRoomEventHandler, TalkAssignedToRoomEventHandler>();
        services.AddScoped<ITalkUnscheduledEventHandler, TalkUnscheduledEventHandler>();
        services.AddScoped<ISpeakerProfileCreatedEventHandler, SpeakerProfileCreatedEventHandler>();
        services.AddScoped<IConferenceCreatedEventHandler, ConferenceCreatedEventHandler>();
        services.AddScoped<IConferenceRenamedEventHandler, ConferenceRenamedEventHandler>();
        services.AddScoped<
            IConferenceDetailsUpdatedEventHandler,
            ConferenceDetailsUpdatedEventHandler
        >();
        services.AddScoped<
            IConferenceStatusChangedEventHandler,
            ConferenceStatusChangedEventHandler
        >();
        services.AddScoped<
            ITalkWithdrawalRequestedEventHandler,
            TalkWithdrawalRequestedEventHandler
        >();
        services.AddScoped<ITalkSubmissionKeptEventHandler, TalkSubmissionKeptEventHandler>();
        services.AddScoped<
            ITalkSubmissionWithdrawnEventHandler,
            TalkSubmissionWithdrawnEventHandler
        >();
        services.AddScoped<ITalkWithdrawalRefusedEventHandler, TalkWithdrawalRefusedEventHandler>();
        services.AddScoped<TalkWithdrawalRequestUpdater>();
        services.AddScoped<TalkWithdrawalAnswer>();
        services.AddScoped<TalkSubmissionStatusUpdater>();
        services.AddScoped<TalkSubmissionScheduleUpdater>();

        return services;
    }
}
