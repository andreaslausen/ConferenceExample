using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.DefineTalkType;
using ConferenceExample.Conference.Application.GetConferenceTalkTypes;
using ConferenceExample.Conference.Application.UpdateTalkType;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Changing the name and duration of a conference's talk types. The talk types are projected
/// asynchronously, so they are read back both from the read model in the database and through the
/// API, polling for both.
/// </summary>
[Binding]
public class ConferenceTalkTypeSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Given("the organizer has defined the talk type {string} of {int} minutes for the conference")]
    public async Task GivenTheOrganizerHasDefinedTheTalkType(string name, int minutes)
    {
        state.SignInAsOrganizer();

        var response = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talk-types",
            new DefineTalkTypeDto(name, minutes)
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var talkType = await response.Content.ReadFromJsonAsync<TalkTypeDefinedDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(talkType);
        state.TalkTypeIds[name] = talkType.TalkTypeId;
    }

    [When("the organizer changes the talk type {string} to the name {string} and {int} minutes")]
    public async Task WhenTheOrganizerChangesTheTalkType(
        string name,
        string newName,
        int minutes
    ) => await ChangeTalkType(state.TalkTypeIds[name], name, newName, minutes);

    [When("the organizer changes an unknown talk type to the name {string} and {int} minutes")]
    public async Task WhenTheOrganizerChangesAnUnknownTalkType(string newName, int minutes) =>
        await ChangeTalkType(Guid.CreateVersion7(), null, newName, minutes);

    [When(
        "the other organizer tries to change the talk type {string} to the name {string} and {int} minutes"
    )]
    public async Task WhenTheOtherOrganizerTriesToChangeTheTalkType(
        string name,
        string newName,
        int minutes
    )
    {
        state.SignInAsOtherOrganizer();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talk-types/{state.TalkTypeIds[name]}",
            new UpdateTalkTypeDto(newName, minutes)
        );
    }

    [Then("the conference no longer offers the talk type {string}")]
    public async Task ThenTheConferenceNoLongerOffersTheTalkType(string name)
    {
        // Persisted state: the conference read model in MongoDB.
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<IConferenceReadModelRepository>();
                var result = await repository.GetById(
                    new ConferenceId(new GuidV7(state.ConferenceId))
                );
                if (result.IsFailure)
                    return null;

                return result.Value.TalkTypes.All(tt => tt.Name != name) ? result.Value : null;
            },
            $"Conference {state.ConferenceId} read model without the talk type {name}"
        );

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/talk-types"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var talkTypes = await response.Content.ReadFromJsonAsync<
                    List<GetConferenceTalkTypesDto>
                >(ResponseJsonOptions);
                return talkTypes?.All(tt => tt.Name != name) == true ? talkTypes : null;
            },
            $"GET /api/conferences/{state.ConferenceId}/talk-types without {name}"
        );
    }

    private async Task ChangeTalkType(Guid talkTypeId, string? name, string newName, int minutes)
    {
        state.SignInAsOrganizer();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talk-types/{talkTypeId}",
            new UpdateTalkTypeDto(newName, minutes)
        );

        if (name is not null && state.LastResponse.StatusCode == HttpStatusCode.NoContent)
        {
            state.TalkTypeIds.Remove(name);
            state.TalkTypeIds[newName] = talkTypeId;
        }
    }
}
