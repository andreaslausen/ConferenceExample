using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetConferenceTalks;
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
/// A speaker takes a submission back from a conference. The Talk context hides the submission, and
/// the Conference context drops the talk from its own lists; both hear of it from the talk's
/// event, so the outcome steps poll.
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

    [Then("the withdrawal succeeds with status {int}")]
    [Then("the withdrawal is refused with status {int}")]
    public void ThenTheWithdrawalHasStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then("the withdrawal is refused because the program is published")]
    public async Task ThenTheWithdrawalIsRefusedBecauseTheProgramIsPublished()
    {
        var problem = await state.LastResponse.Content.ReadFromJsonAsync<ProblemDetails>(
            ResponseJsonOptions
        );
        Assert.NotNull(problem);
        Assert.Contains("published conference program", problem.Detail);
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
