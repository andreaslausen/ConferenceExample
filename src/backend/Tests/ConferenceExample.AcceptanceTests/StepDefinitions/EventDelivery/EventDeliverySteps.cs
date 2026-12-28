using System.Net;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.AcceptanceTests.StepDefinitions.Talk;
using ConferenceExample.EventStore;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.EventDelivery;

/// <summary>
/// Reliable delivery of committed events, domain events and integration events alike. A crash
/// between commit and delivery is simulated by stopping both dispatchers — the events are then
/// committed (the API call succeeds) but nothing reaches the subscribers — and a restart by starting
/// them again. Like a real restart, they then have to find and deliver what was left behind.
/// </summary>
[Binding]
public class EventDeliverySteps(HttpClient httpClient, ScenarioState state)
{
    // The speaker events this scenario breaks. Subscribed once for the whole run: the event bus
    // lives as long as the shared test host and has no way to unsubscribe.
    private const string SpeakerProfileCreatedEventType = "SpeakerProfileCreatedEvent";

    private const string TalkTitleEditedEventType = "TalkTitleEditedEvent";

    private const string SpeakerProfileChangedIntegrationEventType =
        "speaker.speaker-profile-changed.v1";

    private static readonly FailingSubscriber FailingProfileSubscriber = new();
    private static readonly FailingSubscriber FailingIntegrationSubscriber = new();
    private static readonly FailingSubscriber FailingTitleSubscriber = new();
    private static readonly Lock SubscribeLock = new();
    private static readonly HashSet<string> SubscribedEventTypes = [];

    private bool _domainDeliveryStopped;
    private bool _integrationDeliveryStopped;

    [AfterScenario]
    public async Task LeaveDeliveryRunning()
    {
        FailingProfileSubscriber.Disarm();
        FailingTitleSubscriber.Disarm();
        FailingIntegrationSubscriber.Disarm();

        await StartDelivery();
    }

    [Given("event delivery is down")]
    public async Task GivenEventDeliveryIsDown()
    {
        await GivenDeliveryOfDomainEventsIsDown();
        await IntegrationDispatcher.StopAsync(CancellationToken.None);
        _integrationDeliveryStopped = true;
    }

    [Given("only the delivery of domain events is down")]
    public async Task GivenDeliveryOfDomainEventsIsDown()
    {
        await Dispatcher.StopAsync(CancellationToken.None);
        _domainDeliveryStopped = true;
    }

    [Given("the decision and the withdrawal request are projected at the same time")]
    public void GivenTheDecisionAndTheWithdrawalRequestAreProjectedAtTheSameTime() =>
        AcceptanceTestEnvironment.Factory.SubmissionWriteRace.Arm();

    [Then("both projections have met")]
    public void ThenBothProjectionsHaveMet() =>
        Assert.True(AcceptanceTestEnvironment.Factory.SubmissionWriteRace.Happened);

    [Given("the next delivery of a speaker profile event fails")]
    public void GivenTheNextDeliveryOfASpeakerProfileEventFails()
    {
        Subscribe<IEventBus>(SpeakerProfileCreatedEventType, FailingProfileSubscriber);
        FailingProfileSubscriber.ArmForNextDelivery();
    }

    [Given("every delivery of a talk title change fails")]
    public void GivenEveryDeliveryOfATalkTitleChangeFails()
    {
        Subscribe<IEventBus>(TalkTitleEditedEventType, FailingTitleSubscriber);
        FailingTitleSubscriber.ArmForEveryDelivery();
    }

    [Given("every delivery of a speaker profile to other contexts fails")]
    public void GivenEveryDeliveryOfASpeakerProfileToOtherContextsFails()
    {
        Subscribe<IIntegrationEventBus>(
            SpeakerProfileChangedIntegrationEventType,
            FailingIntegrationSubscriber
        );
        FailingIntegrationSubscriber.ArmForEveryDelivery();
    }

    [When("the other contexts can receive speaker profiles again")]
    public void WhenTheOtherContextsCanReceiveSpeakerProfilesAgain() =>
        FailingIntegrationSubscriber.Disarm();

    [When("the Talk context loses its copy of the conferences")]
    public async Task WhenTheTalkContextLosesItsCopyOfTheConferences() =>
        await Database.DropCollectionAsync("talk_conference_replica");

    [When("every integration event is delivered again")]
    public Task WhenEveryIntegrationEventIsDeliveredAgain() =>
        DeliverAgain(
            IntegrationEventLog,
            AcceptanceTestEnvironment.Factory.Services.GetRequiredService<MongoDbIntegrationEventLog>()
        );

    [When("the delivery of every waiting integration event has already failed {int} times")]
    public Task WhenTheDeliveryHasAlreadyFailed(int attempts) =>
        IntegrationEventLog.UpdateManyAsync(
            e => e.DispatchedAt == null,
            Builders<OutboxEntry>.Update.Set(e => e.Attempts, attempts)
        );

    [Given("the next projection of a new submission fails")]
    public void GivenTheNextProjectionOfANewSubmissionFails() =>
        AcceptanceTestEnvironment.Factory.SubmissionProjectionFault.ArmForNextSubmission();

    [Given("the Conference context cannot store speaker profiles")]
    public void GivenTheConferenceContextCannotStoreSpeakerProfiles() =>
        AcceptanceTestEnvironment.Factory.SpeakerReplicationFault.Start();

    [Given("the Conference context knows the speaker")]
    public Task GivenTheConferenceContextKnowsTheSpeaker() =>
        SpeakerReplication.WaitUntilConferenceContextKnows(state.SpeakerId);

    [When("the Conference context can store speaker profiles again")]
    public void WhenTheConferenceContextCanStoreSpeakerProfilesAgain() =>
        AcceptanceTestEnvironment.Factory.SpeakerReplicationFault.Stop();

    [When("event delivery is restarted")]
    public Task WhenEventDeliveryIsRestarted() => StartDelivery();

    [When("every event is delivered again")]
    public async Task WhenEveryEventIsDeliveredAgain()
    {
        // As if every delivery had been lost right before it was recorded.
        await DeliverAgain(
            Outbox,
            AcceptanceTestEnvironment.Factory.Services.GetRequiredService<MongoDbOutbox>()
        );
        await WhenEveryIntegrationEventIsDeliveredAgain();
    }

    [Then("{int} event(s) is/are waiting for delivery in the outbox")]
    public async Task ThenEventsAreWaitingForDelivery(int expectedCount)
    {
        Assert.Equal(expectedCount, await CountUndelivered());
    }

    [Then("{int} integration event(s) is/are waiting for delivery")]
    public async Task ThenIntegrationEventsAreWaitingForDelivery(int expectedCount)
    {
        Assert.Equal(
            expectedCount,
            await IntegrationEventLog.CountDocumentsAsync(e => e.DispatchedAt == null)
        );
    }

    [Then("no integration events are waiting for delivery")]
    public Task ThenNoIntegrationEventsAreWaitingForDelivery() =>
        Eventually.Succeeds(
            async () =>
                await IntegrationEventLog.CountDocumentsAsync(e => e.DispatchedAt == null) == 0
                    ? new object()
                    : null,
            "All integration events being delivered"
        );

    [Then("no events are waiting for delivery in the outbox")]
    public async Task ThenNoEventsAreWaitingForDelivery()
    {
        await Eventually.Succeeds(
            async () =>
                await CountUndelivered() == 0
                && await IntegrationEventLog.CountDocumentsAsync(e => e.DispatchedAt == null) == 0
                    ? new object()
                    : null,
            "All domain and integration events being delivered"
        );
    }

    [Then("the outbox holds {int} {string} event(s)")]
    public async Task ThenTheOutboxHoldsEvents(int expectedCount, string eventType)
    {
        // Delivered entries are kept for a while, so this also counts the ones already handled.
        Assert.Equal(
            expectedCount,
            await Outbox.CountDocumentsAsync(e => e.EventType == eventType)
        );
    }

    [Then("the integration event log holds {int} {string} event(s)")]
    public async Task ThenTheIntegrationEventLogHoldsEvents(int expectedCount, string eventType)
    {
        Assert.Equal(
            expectedCount,
            await IntegrationEventLog.CountDocumentsAsync(e => e.EventType == eventType)
        );
    }

    [Then("the delivery of the speaker profile to other contexts is retried")]
    public async Task ThenTheDeliveryToOtherContextsIsRetried()
    {
        await Eventually.Succeeds(
            async () =>
                await IntegrationEventLog
                    .Find(e =>
                        e.EventType == SpeakerProfileChangedIntegrationEventType && e.Attempts > 1
                    )
                    .FirstOrDefaultAsync(),
            "Repeated failed deliveries being recorded in the integration event log"
        );
    }

    [Then("the speaker cannot read their profile yet")]
    public async Task ThenTheSpeakerCannotReadTheirProfileYet()
    {
        state.SignInAsSpeaker();

        var response = await httpClient.GetAsync("/api/speakers/profile");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Then("the delivery of the event is retried")]
    public async Task ThenTheDeliveryOfTheEventIsRetried()
    {
        var entry = await Eventually.Succeeds(
            async () =>
                await Outbox
                    .Find(e => e.EventType == SpeakerProfileCreatedEventType && e.Attempts > 0)
                    .FirstOrDefaultAsync(),
            "A failed delivery being recorded in the outbox"
        );

        Assert.Equal(1, entry.Attempts);
    }

    private static void Subscribe<TBus>(string eventType, FailingSubscriber subscriber)
        where TBus : class, IEventBus
    {
        lock (SubscribeLock)
        {
            if (SubscribedEventTypes.Add(eventType))
            {
                AcceptanceTestEnvironment
                    .Factory.Services.GetRequiredService<TBus>()
                    .Subscribe(eventType, subscriber.Handle);
            }
        }
    }

    private static OutboxDispatcher Dispatcher =>
        AcceptanceTestEnvironment.Factory.Services.GetRequiredService<OutboxDispatcher>();

    private static IntegrationEventDispatcher IntegrationDispatcher =>
        AcceptanceTestEnvironment.Factory.Services.GetRequiredService<IntegrationEventDispatcher>();

    private static IMongoDatabase Database =>
        AcceptanceTestEnvironment.Factory.Services.GetRequiredService<IMongoDatabase>();

    // Read straight from the collections: the dispatchers' own view of them is internal.
    private static IMongoCollection<OutboxEntry> Outbox =>
        Database.GetCollection<OutboxEntry>(MongoDbOutbox.CollectionName);

    private static IMongoCollection<OutboxEntry> IntegrationEventLog =>
        Database.GetCollection<OutboxEntry>(MongoDbIntegrationEventLog.IntegrationCollectionName);

    // Only what was stopped: starting a running dispatcher would deliver everything twice.
    private async Task StartDelivery()
    {
        if (_domainDeliveryStopped)
            await Dispatcher.StartAsync(CancellationToken.None);
        if (_integrationDeliveryStopped)
            await IntegrationDispatcher.StartAsync(CancellationToken.None);

        _domainDeliveryStopped = false;
        _integrationDeliveryStopped = false;
    }

    private static async Task DeliverAgain(
        IMongoCollection<OutboxEntry> entries,
        MongoDbOutbox outbox
    )
    {
        await entries.UpdateManyAsync(
            Builders<OutboxEntry>.Filter.Empty,
            Builders<OutboxEntry>
                .Update.Set(e => e.DispatchedAt, null)
                .Set(e => e.Attempts, 0)
                .Set(e => e.NextAttemptAt, DateTimeOffset.UtcNow)
        );

        outbox.Signal();
    }

    private static async Task<long> CountUndelivered() =>
        await Outbox.CountDocumentsAsync(e => e.DispatchedAt == null);

    /// <summary>A subscriber that fails the next delivery, or every one, until disarmed.</summary>
    private sealed class FailingSubscriber
    {
        private int _failuresLeft;

        public void ArmForNextDelivery() => Interlocked.Exchange(ref _failuresLeft, 1);

        public void ArmForEveryDelivery() => Interlocked.Exchange(ref _failuresLeft, int.MaxValue);

        public void Disarm() => Interlocked.Exchange(ref _failuresLeft, 0);

        public Task Handle(StoredEvent storedEvent) =>
            Interlocked.Decrement(ref _failuresLeft) >= 0
                ? Task.FromException(new InvalidOperationException("Simulated handler failure."))
                : Task.CompletedTask;
    }
}
