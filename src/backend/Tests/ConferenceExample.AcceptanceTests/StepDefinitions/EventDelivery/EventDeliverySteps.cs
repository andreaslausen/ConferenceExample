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
/// Reliable delivery of committed events. A crash between commit and delivery is simulated by
/// stopping the outbox dispatcher — the events are then committed (the API call succeeds) but
/// nothing reaches the subscribers — and a restart by starting it again. Like a real restart, it
/// then has to find and deliver what was left behind in the outbox.
/// </summary>
[Binding]
public class EventDeliverySteps(HttpClient httpClient, ScenarioState state)
{
    // The speaker events this scenario breaks. Subscribed once for the whole run: the event bus
    // lives as long as the shared test host and has no way to unsubscribe.
    private const string SpeakerProfileCreatedEventType = "SpeakerProfileCreatedEvent";

    private const string TalkTitleEditedEventType = "TalkTitleEditedEvent";

    private static readonly FailingSubscriber FailingProfileSubscriber = new();
    private static readonly FailingSubscriber FailingTitleSubscriber = new();
    private static readonly Lock SubscribeLock = new();
    private static readonly HashSet<string> SubscribedEventTypes = [];

    private bool _deliveryStopped;

    [AfterScenario]
    public async Task LeaveDeliveryRunning()
    {
        FailingProfileSubscriber.Disarm();
        FailingTitleSubscriber.Disarm();

        if (_deliveryStopped)
            await Dispatcher.StartAsync(CancellationToken.None);
    }

    [Given("event delivery is down")]
    public async Task GivenEventDeliveryIsDown()
    {
        await Dispatcher.StopAsync(CancellationToken.None);
        _deliveryStopped = true;
    }

    [Given("the next delivery of a speaker profile event fails")]
    public void GivenTheNextDeliveryOfASpeakerProfileEventFails()
    {
        Subscribe(SpeakerProfileCreatedEventType, FailingProfileSubscriber);
        FailingProfileSubscriber.ArmForNextDelivery();
    }

    [Given("every delivery of a talk title change fails")]
    public void GivenEveryDeliveryOfATalkTitleChangeFails()
    {
        Subscribe(TalkTitleEditedEventType, FailingTitleSubscriber);
        FailingTitleSubscriber.ArmForEveryDelivery();
    }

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
    public async Task WhenEventDeliveryIsRestarted()
    {
        await Dispatcher.StartAsync(CancellationToken.None);
        _deliveryStopped = false;
    }

    [When("every event is delivered again")]
    public async Task WhenEveryEventIsDeliveredAgain()
    {
        // As if every delivery had been lost right before it was recorded.
        await Outbox.UpdateManyAsync(
            Builders<OutboxEntry>.Filter.Empty,
            Builders<OutboxEntry>
                .Update.Set(e => e.DispatchedAt, null)
                .Set(e => e.Attempts, 0)
                .Set(e => e.NextAttemptAt, DateTimeOffset.UtcNow)
        );

        AcceptanceTestEnvironment.Factory.Services.GetRequiredService<MongoDbOutbox>().Signal();
    }

    [Then("{int} event(s) is/are waiting for delivery in the outbox")]
    public async Task ThenEventsAreWaitingForDelivery(int expectedCount)
    {
        Assert.Equal(expectedCount, await CountUndelivered());
    }

    [Then("no events are waiting for delivery in the outbox")]
    public async Task ThenNoEventsAreWaitingForDelivery()
    {
        await Eventually.Succeeds(
            async () => await CountUndelivered() == 0 ? new object() : null,
            "All events in the outbox being delivered"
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

    private static void Subscribe(string eventType, FailingSubscriber subscriber)
    {
        lock (SubscribeLock)
        {
            if (SubscribedEventTypes.Add(eventType))
            {
                AcceptanceTestEnvironment
                    .Factory.Services.GetRequiredService<IEventBus>()
                    .Subscribe(eventType, subscriber.Handle);
            }
        }
    }

    private static OutboxDispatcher Dispatcher =>
        AcceptanceTestEnvironment.Factory.Services.GetRequiredService<OutboxDispatcher>();

    // Read straight from the collection: the dispatcher's own view of it is internal.
    private static IMongoCollection<OutboxEntry> Outbox =>
        AcceptanceTestEnvironment
            .Factory.Services.GetRequiredService<IMongoDatabase>()
            .GetCollection<OutboxEntry>(MongoDbOutbox.CollectionName);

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
