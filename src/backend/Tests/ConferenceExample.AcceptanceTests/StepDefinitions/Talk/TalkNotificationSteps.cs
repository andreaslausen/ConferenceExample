using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Talk.Application.GetCoSpeakerInvitations;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkNotifications;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Persistence;
using ConferenceExample.Talk.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// What is new to a speaker, and how looking at the talks marks it as seen. The decision and the
/// schedule reach the Talk context as projected events, so the steps that wait for news poll; marking
/// something as seen is an event too, so what follows it is polled for as well. The submission
/// document in the database is checked as well as the API.
/// </summary>
[Binding]
public class TalkNotificationSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private List<GetMyTalksDto> _openedList = [];
    private List<GetTalkSubmissionsDto> _openedSubmissions = [];

    [Then("the speaker without a profile has no news, no talks and no invitations")]
    public async Task ThenTheSpeakerWithoutAProfileHasNothing()
    {
        state.SignInAsSpeaker();

        var notifications = await GetNewCount();
        Assert.Equal(0, notifications?.NewCount);
        Assert.Equal(0, notifications?.InvitationCount);

        var talksResponse = await httpClient.GetAsync("/api/talks/my-talks?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, talksResponse.StatusCode);
        var talks = await talksResponse.Content.ReadFromJsonAsync<PagedResult<GetMyTalksDto>>(
            ResponseJsonOptions
        );
        Assert.Empty(talks!.Items);
        Assert.Equal(0, talks.TotalCount);

        var invitationsResponse = await httpClient.GetAsync("/api/talks/invitations");
        Assert.Equal(HttpStatusCode.OK, invitationsResponse.StatusCode);
        var invitations = await invitationsResponse.Content.ReadFromJsonAsync<
            List<GetCoSpeakerInvitationsDto>
        >(ResponseJsonOptions);
        Assert.Empty(invitations!);
    }

    [When("the speaker opens the list of their talks")]
    public async Task WhenTheSpeakerOpensTheListOfTheirTalks()
    {
        state.SignInAsSpeaker();
        await OpenTheList();
    }

    [When("the other speaker opens the list of their talks")]
    public async Task WhenTheOtherSpeakerOpensTheListOfTheirTalks()
    {
        state.SignInAsOtherSpeaker();
        await OpenTheList();
    }

    [When("the speaker opens the talk")]
    public async Task WhenTheSpeakerOpensTheTalk()
    {
        state.SignInAsSpeaker();
        await OpenTheTalk();
    }

    [When("the other speaker opens the talk")]
    public async Task WhenTheOtherSpeakerOpensTheTalk()
    {
        state.SignInAsOtherSpeaker();
        await OpenTheTalk();
    }

    [When("the speaker marks {int} talks as seen")]
    public async Task WhenTheSpeakerMarksTalksAsSeen(int count)
    {
        state.SignInAsSpeaker();
        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/talks/seen",
            new { TalkIds = Enumerable.Range(0, count).Select(_ => Guid.CreateVersion7()) }
        );
    }

    [When("the other speaker marks the talk as seen")]
    public async Task WhenTheOtherSpeakerMarksTheTalkAsSeen()
    {
        state.SignInAsOtherSpeaker();
        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/talks/seen",
            new { TalkIds = new[] { state.TalkId } }
        );
    }

    [Then("the talk's event stream records no look at it")]
    public async Task ThenTheEventStreamRecordsNoLook()
    {
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var eventStore = scope.ServiceProvider.GetRequiredService<ITalkEventStore>();

        var events = await eventStore.GetEvents(state.TalkId);

        Assert.NotEmpty(events);
        Assert.DoesNotContain(events, e => e.EventType == nameof(TalkSeenBySpeakerEvent));
    }

    [When("the organizer asks for the new notifications")]
    public async Task WhenTheOrganizerAsksForTheNewNotifications()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.GetAsync("/api/talks/notifications");
    }

    [Then("the speaker has {int} new notification(s)")]
    public async Task ThenTheSpeakerHasNotifications(int expected)
    {
        state.SignInAsSpeaker();
        Assert.Equal(expected, (await GetNewCount())?.NewCount);
    }

    [Then("the other speaker has {int} new notification(s)")]
    public async Task ThenTheOtherSpeakerHasNotifications(int expected)
    {
        state.SignInAsOtherSpeaker();
        Assert.Equal(expected, (await GetNewCount())?.NewCount);
    }

    [Then("the speaker eventually has {int} new notification(s)")]
    public async Task ThenTheSpeakerEventuallyHasNotifications(int expected)
    {
        state.SignInAsSpeaker();
        await WaitForNewCount(expected);
    }

    [Then("the other speaker eventually has {int} new notification(s)")]
    public async Task ThenTheOtherSpeakerEventuallyHasNotifications(int expected)
    {
        state.SignInAsOtherSpeaker();
        await WaitForNewCount(expected);
    }

    [Then("the submission document records the decision as new")]
    public async Task ThenTheDocumentRecordsTheDecision()
    {
        var document = await WaitForSubmissionDocument(d => d.DecisionChangedAt is not null);
        Assert.Null(document.ScheduleChangedAt);
    }

    [Then("the submission document records the schedule as new")]
    public async Task ThenTheDocumentRecordsTheSchedule()
    {
        var document = await WaitForSubmissionDocument(d => d.ScheduleChangedAt is not null);
        Assert.NotNull(document.DecisionChangedAt);
    }

    [Then("the submission document records nothing as new")]
    public async Task ThenTheDocumentRecordsNothing()
    {
        var document = await WaitForSubmissionDocument(_ => true);
        Assert.Null(document.DecisionChangedAt);
        Assert.Null(document.ScheduleChangedAt);
    }

    [Then("the database remembers that the speaker has seen the talk")]
    public async Task ThenTheDatabaseRemembersThatTheSpeakerHasSeenTheTalk()
    {
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITalkSeenReadModelRepository>();

        var talkId = new TalkId(new GuidV7(state.TalkId));
        await Eventually.Succeeds(
            async () =>
            {
                var seenAt = await repository.GetSeenAt(
                    new SpeakerId(new GuidV7(state.SpeakerId)),
                    [talkId]
                );
                return seenAt.ContainsKey(state.TalkId) ? seenAt : null;
            },
            $"The database remembering that talk {state.TalkId} was seen"
        );
    }

    [Then("the opened list shows the new decision")]
    public void ThenTheOpenedListShowsTheNewDecision() =>
        Assert.True(SubmissionInOpenedList().HasNewDecision);

    [Then("the opened list shows nothing new")]
    public void ThenTheOpenedListShowsNothingNew()
    {
        var submission = SubmissionInOpenedList();
        Assert.False(submission.HasNewDecision);
        Assert.False(submission.HasNewSchedule);
    }

    [Then("the opened talk shows the new decision")]
    public void ThenTheOpenedTalkShowsTheNewDecision() =>
        Assert.True(SubmissionInOpenedTalk().HasNewDecision);

    [Then("the opened talk shows the new decision with the reason {string}")]
    public void ThenTheOpenedTalkShowsTheNewDecisionWithTheReason(string reason)
    {
        var submission = SubmissionInOpenedTalk();
        Assert.True(submission.HasNewDecision);
        Assert.Equal(reason, submission.DecisionReason);
    }

    [Then("the opened talk shows the new schedule")]
    public void ThenTheOpenedTalkShowsTheNewSchedule() =>
        Assert.True(SubmissionInOpenedTalk().HasNewSchedule);

    [Then("the opened talk shows nothing new")]
    public void ThenTheOpenedTalkShowsNothingNew()
    {
        var submission = SubmissionInOpenedTalk();
        Assert.False(submission.HasNewDecision);
        Assert.False(submission.HasNewSchedule);
    }

    // What the frontend does when the page of the talks is shown: read the list, then tell the API
    // which talks it has shown.
    private async Task OpenTheList()
    {
        var page = await httpClient.GetFromJsonAsync<PagedResult<GetMyTalksDto>>(
            "/api/talks/my-talks?page=1&pageSize=50",
            ResponseJsonOptions
        );
        _openedList = page!.Items.ToList();

        await MarkSeen(_openedList.Select(t => t.Id));
    }

    private async Task OpenTheTalk()
    {
        _openedSubmissions = (
            await httpClient.GetFromJsonAsync<List<GetTalkSubmissionsDto>>(
                $"/api/talks/{state.TalkId}/submissions",
                ResponseJsonOptions
            )
        )!;

        await MarkSeen([state.TalkId]);
    }

    private async Task MarkSeen(IEnumerable<Guid> talkIds)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/talks/seen",
            new { TalkIds = talkIds }
        );
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private GetMyTalksSubmissionDto SubmissionInOpenedList() =>
        Assert.Single(Assert.Single(_openedList, t => t.Id == state.TalkId).Submissions, s =>
            s.ConferenceId == state.ConferenceId
        );

    private GetTalkSubmissionsDto SubmissionInOpenedTalk() =>
        Assert.Single(_openedSubmissions, s => s.ConferenceId == state.ConferenceId);

    private async Task<GetTalkNotificationsDto?> GetNewCount()
    {
        var response = await httpClient.GetAsync("/api/talks/notifications");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<GetTalkNotificationsDto>(
            ResponseJsonOptions
        );
    }

    private Task<GetTalkNotificationsDto> WaitForNewCount(int expected) =>
        Eventually.Succeeds(
            async () =>
            {
                var notifications = await GetNewCount();
                return notifications?.NewCount == expected ? notifications : null;
            },
            $"GET /api/talks/notifications reporting {expected} new notification(s)"
        );

    private Task<TalkSubmissionDocument> WaitForSubmissionDocument(
        Func<TalkSubmissionDocument, bool> matches
    ) =>
        Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkSubmissionDocumentRepository>();
                var document = await repository.Get(state.TalkId, state.ConferenceId);
                return document is not null && matches(document) ? document : null;
            },
            $"Submission of talk {state.TalkId} to conference {state.ConferenceId} in the database"
        );
}
