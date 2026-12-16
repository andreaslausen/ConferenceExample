using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// What a speaker can no longer do with a talk that a conference accepted and published in its
/// program. The Talk BC learns about the publication from the Conference BC's events, so the
/// scenarios wait for it before they act, just as they wait for every other projection.
/// </summary>
[Binding]
public class TalkPublishedProgramSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the speaker tries to rename the talk to {string}")]
    public async Task WhenTheSpeakerTriesToRenameTheTalk(string title)
    {
        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/talks/{state.TalkId}",
            new EditTalkDto(title, "An overview of Domain-Driven Design", [])
        );
    }

    [When("the speaker deletes the talk titled {string}")]
    public async Task WhenTheSpeakerDeletesTheTalkTitled(string title)
    {
        state.SignInAsSpeaker();

        var response = await httpClient.GetAsync("/api/talks/my-talks?page=1&pageSize=50");
        var talks = await response.Content.ReadFromJsonAsync<PagedResult<GetMyTalksDto>>(
            ResponseJsonOptions
        );
        var talk = Assert.Single(talks!.Items, t => t.Title == title);

        state.LastResponse = await httpClient.DeleteAsync($"/api/talks/{talk.Id}");
    }

    [Then("the talk is eventually part of a published program")]
    public async Task ThenTheTalkIsEventuallyPartOfAPublishedProgram()
    {
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var replica = scope.ServiceProvider.GetRequiredService<IPublishedProgramReplica>();
                var isPublished = await replica.IsInPublishedProgram(
                    new TalkId(new GuidV7(state.TalkId))
                );
                return isPublished ? "published" : null;
            },
            $"Talk {state.TalkId} being known as part of a published program"
        );
    }

    [Then("the talk request is refused because it is part of a published program")]
    public async Task ThenTheTalkRequestIsRefusedBecauseItIsPartOfAPublishedProgram()
    {
        var problem = await state.LastResponse.Content.ReadFromJsonAsync<ProblemDetails>(
            ResponseJsonOptions
        );
        Assert.NotNull(problem);
        Assert.Contains("published conference program", problem.Detail);
    }
}
