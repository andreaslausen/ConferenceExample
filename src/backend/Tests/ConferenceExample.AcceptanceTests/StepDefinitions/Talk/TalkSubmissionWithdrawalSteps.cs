using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Persistence.Projections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;
using ConferenceTalkRepository = ConferenceExample.Conference.Persistence.Projections.IConferenceTalkDocumentRepository;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// A speaker asks a conference for a submission back. The request and the conference's answer travel
/// as events between the two contexts, so the outcome steps poll.
/// </summary>
[Binding]
public class TalkSubmissionWithdrawalSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the speaker withdraws the submission")]
    public async Task WhenTheSpeakerWithdrawsTheSubmission()
    {
        state.SignInAsSpeaker();
        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/talks/{state.TalkId}/submissions/{state.ConferenceId}"
        );
    }

    [When("the other speaker tries to withdraw the submission")]
    public async Task WhenTheOtherSpeakerTriesToWithdrawTheSubmission()
    {
        state.SignInAsOtherSpeaker();
        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/talks/{state.TalkId}/submissions/{state.ConferenceId}"
        );
    }

    [When(
        "the speaker tries to withdraw a submission to a conference the talk was not submitted to"
    )]
    public async Task WhenTheSpeakerTriesToWithdrawASubmissionThatDoesNotExist()
    {
        state.SignInAsSpeaker();
        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/talks/{state.TalkId}/submissions/{Guid.CreateVersion7()}"
        );
    }

    [Then("the withdrawal is accepted with status {int}")]
    [Then("the withdrawal is refused with status {int}")]
    public void ThenTheWithdrawalHasStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    // Subscribed once for the whole run, after the application's own subscribers: the event bus
    // lives as long as the shared test host and has no way to unsubscribe. The dispatcher delivers
    // one event at a time, so while this one waits, the conference's answer stays in the outbox.
    private static TaskCompletionSource? _heldBack;
    private static bool _subscribed;

    [Given("the conference's answers to withdrawals are held back")]
    public void GivenTheConferencesAnswersToWithdrawalsAreHeldBack()
    {
        if (!_subscribed)
        {
            AcceptanceTestEnvironment
                .Factory.Services.GetRequiredService<IEventBus>()
                .Subscribe("TalkWithdrawalRequestedEvent", _ =>
                    _heldBack?.Task ?? Task.CompletedTask
                );
            _subscribed = true;
        }

        _heldBack = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    [When("the conference's answers are let through")]
    [AfterScenario]
    public void LetTheConferencesAnswersThrough()
    {
        _heldBack?.TrySetResult();
        _heldBack = null;
    }

    [When("a withdrawal stored before confirmations existed is delivered")]
    public async Task WhenAWithdrawalStoredBeforeConfirmationsExistedIsDelivered()
    {
        // The shape such an event has in the store: no request id. It is queued as if it had been
        // committed but not delivered before the update.
        var occurredAt = DateTimeOffset.UtcNow;
        var payload = JsonSerializer.Serialize(
            new
            {
                AggregateId = state.TalkId,
                OccurredAt = occurredAt,
                state.ConferenceId,
            }
        );

        await AcceptanceTestEnvironment
            .Factory.Services.GetRequiredService<IEventOutbox>()
            .Enqueue(
                new StoredEvent(
                    Guid.CreateVersion7(),
                    state.TalkId,
                    "TalkWithdrawnFromConferenceEvent",
                    payload,
                    occurredAt,
                    100
                )
            );
    }

    [Then("the submission is eventually awaiting withdrawal")]
    public async Task ThenTheSubmissionIsEventuallyAwaitingWithdrawal()
    {
        await Eventually.Succeeds(
            async () =>
            {
                var document = await FindSubmissionDocument();
                return document is { WithdrawalRequested: true } ? document : null;
            },
            $"Submission of talk {state.TalkId} showing the requested withdrawal"
        );

        var submission = Assert.Single(await GetSubmissions());
        Assert.True(submission.WithdrawalRequested);
        Assert.Equal(nameof(SubmissionStatus.Submitted), submission.Status);
    }

    [Then("the submission is not awaiting withdrawal")]
    public async Task ThenTheSubmissionIsNotAwaitingWithdrawal()
    {
        var document = await FindSubmissionDocument();
        Assert.False(document!.WithdrawalRequested);
        Assert.False(Assert.Single(await GetSubmissions()).WithdrawalRequested);
    }

    [Then("the submission says that the withdrawal was refused")]
    public async Task ThenTheSubmissionSaysThatTheWithdrawalWasRefused()
    {
        var document = await FindSubmissionDocument();
        Assert.NotNull(document!.WithdrawalRefusedAt);
        Assert.Equal(
            document.WithdrawalRefusedAt,
            Assert.Single(await GetSubmissions()).WithdrawalRefusedAt
        );
    }

    [Then("the submission does not say that a withdrawal was refused")]
    public async Task ThenTheSubmissionDoesNotSayThatAWithdrawalWasRefused()
    {
        var document = await FindSubmissionDocument();
        Assert.Null(document!.WithdrawalRefusedAt);
        Assert.Null(Assert.Single(await GetSubmissions()).WithdrawalRefusedAt);
    }

    private async Task<TalkSubmissionDocument?> FindSubmissionDocument()
    {
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var repository =
            scope.ServiceProvider.GetRequiredService<ITalkSubmissionDocumentRepository>();
        return await repository.Get(state.TalkId, state.ConferenceId);
    }

    private async Task<List<GetTalkSubmissionsDto>> GetSubmissions()
    {
        state.SignInAsSpeaker();
        var submissions = await httpClient.GetFromJsonAsync<List<GetTalkSubmissionsDto>>(
            $"/api/talks/{state.TalkId}/submissions",
            ResponseJsonOptions
        );
        return submissions!;
    }

    [Then("the submission is eventually withdrawn")]
    public async Task ThenTheSubmissionIsEventuallyWithdrawn()
    {
        // In the database the submission stays behind as a withdrawn marker ...
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkSubmissionDocumentRepository>();
                var candidate = await repository.Get(state.TalkId, state.ConferenceId);
                return candidate is { Withdrawn: true } ? candidate : null;
            },
            $"Submission of talk {state.TalkId} to conference {state.ConferenceId} being marked withdrawn"
        );
        Assert.True(document.Withdrawn);

        using (var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope())
        {
            var readModels =
                scope.ServiceProvider.GetRequiredService<ITalkSubmissionReadModelRepository>();
            Assert.Empty(await readModels.GetByTalkId(new TalkId(new GuidV7(state.TalkId))));
        }

        // ... and the speaker's own list no longer shows it.
        state.SignInAsSpeaker();
        var submissions = await httpClient.GetFromJsonAsync<List<GetTalkSubmissionsDto>>(
            $"/api/talks/{state.TalkId}/submissions",
            ResponseJsonOptions
        );
        Assert.Empty(submissions!);

        var talk = await Eventually.Succeeds(
            async () =>
            {
                var myTalks = await httpClient.GetFromJsonAsync<PagedResult<GetMyTalksDto>>(
                    "/api/talks/my-talks?page=1&pageSize=50",
                    ResponseJsonOptions
                );
                var candidate = myTalks!.Items.SingleOrDefault(t => t.Id == state.TalkId);
                return candidate is { SubmissionCount: 0 } ? candidate : null;
            },
            $"GET /api/talks/my-talks showing talk {state.TalkId} without submissions"
        );
        Assert.Empty(talk.Submissions);
    }

    [Then("the conference eventually no longer has the talk")]
    public async Task ThenTheConferenceEventuallyNoLongerHasTheTalk()
    {
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ConferenceTalkRepository>();
                return await repository.Get(state.ConferenceId, state.TalkId) is null
                    ? "gone"
                    : null;
            },
            $"Talk {state.TalkId} disappearing from conference {state.ConferenceId}"
        );

        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/talks");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResult<GetConferenceTalksDto>>(
            ResponseJsonOptions
        );
        Assert.DoesNotContain(page!.Items, t => t.Id == state.TalkId);
    }

    [Then("the conference still has the talk")]
    public async Task ThenTheConferenceStillHasTheTalk()
    {
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ConferenceTalkRepository>();
        Assert.NotNull(await repository.Get(state.ConferenceId, state.TalkId));
    }
}
