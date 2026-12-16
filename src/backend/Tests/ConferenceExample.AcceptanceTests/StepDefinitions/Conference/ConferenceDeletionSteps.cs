using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetMyConferences;
using ConferenceExample.Conference.Application.RenameConference;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Deleting a conference. A deletion is projected asynchronously like every other change, so the
/// assertions that something is gone poll — after making sure the conference had reached the read
/// model in the first place, otherwise "not there" would be true before it even began.
/// </summary>
[Binding]
public class ConferenceDeletionSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the organizer deletes the conference")]
    public async Task WhenTheOrganizerDeletesTheConference()
    {
        await WaitUntilConferenceIsProjected();
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.DeleteAsync($"/api/conferences/{state.ConferenceId}");
    }

    [When("the organizer deletes the conference again")]
    public async Task WhenTheOrganizerDeletesTheConferenceAgain()
    {
        // No waiting for the read model here: after the first deletion it is meant to be gone.
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.DeleteAsync($"/api/conferences/{state.ConferenceId}");
    }

    [When("the other organizer deletes the conference")]
    public async Task WhenTheOtherOrganizerDeletesTheConference()
    {
        await WaitUntilConferenceIsProjected();
        state.SignInAsOtherOrganizer();
        state.LastResponse = await httpClient.DeleteAsync($"/api/conferences/{state.ConferenceId}");
    }

    [When("the speaker deletes the conference")]
    public async Task WhenTheSpeakerDeletesTheConference()
    {
        await WaitUntilConferenceIsProjected();
        state.SignInAsSpeaker();
        state.LastResponse = await httpClient.DeleteAsync($"/api/conferences/{state.ConferenceId}");
    }

    [When("the organizer deletes a conference that does not exist")]
    public async Task WhenTheOrganizerDeletesAConferenceThatDoesNotExist()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/conferences/{Guid.CreateVersion7()}"
        );
    }

    [When("the organizer renames the conference to {string}")]
    public async Task WhenTheOrganizerRenamesTheConference(string name)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/name",
            new RenameConferenceDto { Name = name }
        );
    }

    [Then("the conference is deleted")]
    public void ThenTheConferenceIsDeleted() =>
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);

    [Then("the conference eventually no longer exists")]
    public async Task ThenTheConferenceEventuallyNoLongerExists()
    {
        // Persisted state: the conference read model is gone from MongoDB.
        await Eventually.Succeeds(
            async () => await GetConferenceReadModel() is null ? "gone" : null,
            $"Conference {state.ConferenceId} read model being removed"
        );

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var myConferences = await httpClient.GetFromJsonAsync<PagedResult<GetMyConferencesDto>>(
            "/api/conferences/my",
            ResponseJsonOptions
        );
        Assert.NotNull(myConferences);
        Assert.DoesNotContain(myConferences.Items, c => c.Id == state.ConferenceId);
    }

    [Then("the conference still exists with status {word}")]
    public async Task ThenTheConferenceStillExistsWithStatus(string status)
    {
        // Persisted state: the conference read model in MongoDB. The status was set by an earlier
        // step and is projected asynchronously, so the read model may still show the previous
        // one — poll until it has caught up instead of asserting once.
        var readModel = await Eventually.Succeeds(
            async () =>
            {
                var current = await GetConferenceReadModel();
                return current?.Status == status ? current : null;
            },
            $"Conference {state.ConferenceId} reaching status {status} in the read model"
        );
        Assert.Equal(status, readModel.Status);

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task WaitUntilConferenceIsProjected() =>
        await Eventually.Succeeds(
            async () => await GetConferenceReadModel(),
            $"Conference {state.ConferenceId} reaching the read model"
        );

    private async Task<ConferenceDetailsReadModel?> GetConferenceReadModel()
    {
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConferenceReadModelRepository>();
        var result = await repository.GetById(new ConferenceId(new GuidV7(state.ConferenceId)));
        return result.IsSuccess ? result.Value : null;
    }
}
