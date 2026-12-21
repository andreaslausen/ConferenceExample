using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// The organizer's list of submissions, narrowed by status and rating and sorted by rating. The
/// list is a read model fed by the conference's events, so these steps poll until it shows the
/// expected talks (in the expected order) and then check the number the API reports in total.
/// </summary>
[Binding]
public class ConferenceTalkListSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Then(
        "the organizer eventually sees the conference talks with the status {word} listing {string}"
    )]
    public Task ThenTheOrganizerSeesTheTalksWithTheStatus(string status, string titles) =>
        WaitForList($"status={status}", titles);

    [Then(
        "the organizer eventually sees the conference talks with at least {int} stars listing {string}"
    )]
    public Task ThenTheOrganizerSeesTheTalksWithAtLeastStars(int minRating, string titles) =>
        WaitForList($"minRating={minRating}", titles);

    [Then("the organizer eventually sees the conference talks sorted by rating listing {string}")]
    public Task ThenTheOrganizerSeesTheTalksSortedByRating(string titles) =>
        WaitForList("sort=rating", titles);

    [Then(
        "the organizer eventually sees the conference talks with the status {word} and at least {int} stars listing {string}"
    )]
    public Task ThenTheOrganizerSeesTheTalksWithTheStatusAndStars(
        string status,
        int minRating,
        string titles
    ) => WaitForList($"status={status}&minRating={minRating}", titles);

    [Then("the organizer eventually sees the conference talks listing {string}")]
    public Task ThenTheOrganizerSeesTheTalks(string titles) => WaitForList("", titles);

    [When("the organizer tries to list the conference talks with the query {string}")]
    public async Task WhenTheOrganizerTriesToListTheTalks(string query)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.GetAsync(
            $"/api/conferences/{state.ConferenceId}/talks?{query}"
        );
    }

    private async Task WaitForList(string query, string expectedTitles)
    {
        var expected =
            expectedTitles.Length == 0 ? new List<string>() : expectedTitles.Split(", ").ToList();
        state.SignInAsOrganizer();

        // The filter is applied in the database query, before paging, so the total counts only
        // the matching talks. Count and page are read at the same time, so a projection landing
        // in between can make them differ for one request: both are waited for together.
        await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/talks?{query}"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var result = await response.Content.ReadFromJsonAsync<
                    PagedResult<GetConferenceTalksDto>
                >(ResponseJsonOptions);

                return
                    result is not null
                    && result.TotalCount == expected.Count
                    && result.Items.Select(t => t.Title).SequenceEqual(expected)
                    ? result
                    : null;
            },
            $"GET /api/conferences/{state.ConferenceId}/talks?{query} listing {expectedTitles}"
        );
    }
}
