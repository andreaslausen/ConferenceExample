using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Persistence.EventHandlers;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceCreated;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDeleted;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDetailsUpdated;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceRenamed;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceStatusChanged;
using ConferenceExample.Conference.Persistence.EventHandlers.RoomAdded;
using ConferenceExample.Conference.Persistence.EventHandlers.RoomRemoved;
using ConferenceExample.Conference.Persistence.EventHandlers.RoomUpdated;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkAccepted;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkAssignedToRoom;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkRejected;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkReviewed;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkScheduled;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeDefined;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeRemoved;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeUpdated;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkUnscheduled;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkWaitlisted;
using ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotAdded;
using ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotRemoved;
using ConferenceExample.Conference.Persistence.IntegrationEventHandlers;
using ConferenceExample.Conference.Persistence.IntegrationEventHandlers.SpeakerProfileChanged;
using ConferenceExample.Conference.Persistence.IntegrationEventHandlers.SubmissionWithdrawalRequested;
using ConferenceExample.Conference.Persistence.IntegrationEventHandlers.TalkSubmitted;
using ConferenceExample.Conference.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConferenceExample.Conference.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddConferencePersistence(this IServiceCollection services)
    {
        services.TryAddSingleton<IConferenceEventStore, ConferenceEventStore>();

        // Aggregate Repository (Event Store based) - used by command handlers
        services.AddScoped<IConferenceRepository, ConferenceRepository>();

        // Read Model Repositories (MongoDB based) - used by query handlers
        services.AddScoped<IConferenceDocumentRepository, MongoDbConferenceReadModelRepository>();
        services.AddScoped<IConferenceReadModelRepository>(sp =>
            (IConferenceReadModelRepository)sp.GetRequiredService<IConferenceDocumentRepository>()
        );
        services.AddScoped<IConferenceNameLookup>(sp =>
            (IConferenceNameLookup)sp.GetRequiredService<IConferenceDocumentRepository>()
        );
        services.AddScoped<
            IConferenceTalkDocumentRepository,
            MongoDbConferenceTalkReadModelRepository
        >();
        services.AddScoped<IConferenceTalkReadModelRepository>(sp =>
            (IConferenceTalkReadModelRepository)
                sp.GetRequiredService<IConferenceTalkDocumentRepository>()
        );

        // Speaker profiles replicated from the Speaker BC (cross-BC projection)
        services.AddScoped<ISpeakerDocumentRepository, MongoDbSpeakerReplica>();

        // Event Handlers (one per event)
        services.AddScoped<IConferenceCreatedEventHandler, ConferenceCreatedEventHandler>();
        services.AddScoped<IConferenceRenamedEventHandler, ConferenceRenamedEventHandler>();
        services.AddScoped<
            IConferenceStatusChangedEventHandler,
            ConferenceStatusChangedEventHandler
        >();
        services.AddScoped<IConferenceDeletedEventHandler, ConferenceDeletedEventHandler>();
        services.AddScoped<
            IConferenceDetailsUpdatedEventHandler,
            ConferenceDetailsUpdatedEventHandler
        >();
        services.AddScoped<ITalkTypeDefinedEventHandler, TalkTypeDefinedEventHandler>();
        services.AddScoped<ITalkTypeUpdatedEventHandler, TalkTypeUpdatedEventHandler>();
        services.AddScoped<ITalkTypeRemovedEventHandler, TalkTypeRemovedEventHandler>();
        services.AddScoped<IRoomAddedEventHandler, RoomAddedEventHandler>();
        services.AddScoped<IRoomUpdatedEventHandler, RoomUpdatedEventHandler>();
        services.AddScoped<IRoomRemovedEventHandler, RoomRemovedEventHandler>();
        services.AddScoped<ITimeSlotAddedEventHandler, TimeSlotAddedEventHandler>();
        services.AddScoped<ITimeSlotRemovedEventHandler, TimeSlotRemovedEventHandler>();
        services.AddScoped<ITalkAcceptedEventHandler, TalkAcceptedEventHandler>();
        services.AddScoped<ITalkRejectedEventHandler, TalkRejectedEventHandler>();
        services.AddScoped<ITalkWaitlistedEventHandler, TalkWaitlistedEventHandler>();
        services.AddScoped<ITalkReviewedEventHandler, TalkReviewedEventHandler>();
        services.AddScoped<ITalkScheduledEventHandler, TalkScheduledEventHandler>();
        services.AddScoped<ITalkAssignedToRoomEventHandler, TalkAssignedToRoomEventHandler>();
        services.AddScoped<ITalkUnscheduledEventHandler, TalkUnscheduledEventHandler>();

        // Integration event handlers: what the other contexts tell this one
        services.AddScoped<
            ITalkSubmittedIntegrationEventHandler,
            TalkSubmittedIntegrationEventHandler
        >();
        services.AddScoped<
            ISubmissionWithdrawalRequestedIntegrationEventHandler,
            SubmissionWithdrawalRequestedIntegrationEventHandler
        >();
        services.AddScoped<
            ISpeakerProfileChangedIntegrationEventHandler,
            SpeakerProfileChangedIntegrationEventHandler
        >();
        services.AddScoped<ConferenceTalkDocumentUpdater>();
        services.AddScoped<ConferenceTalkWithdrawal>();

        return services;
    }
}
