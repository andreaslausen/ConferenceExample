using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Speaker.Application.SearchSpeakers;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Speaker;

/// <summary>
/// The speaker search reads from the speaker projection, which is updated asynchronously, so
/// the steps that expect to find someone poll until the profile has shown up.
/// </summary>
[Binding]
public class SpeakerSearchSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private PagedResult<SearchSpeakersDto>? _result;
    private string _body = string.Empty;

    [When("the speaker searches for speakers matching {string}")]
    public async Task WhenTheSpeakerSearches(string query)
    {
        state.SignInAsSpeaker();
        await Search(query, 1, 20);
    }

    [When("the speaker searches for speakers matching {string} once {string} is found")]
    public async Task WhenTheSpeakerSearchesOnceFound(string query, string expectedName)
    {
        state.SignInAsSpeaker();
        await SearchUntilFound(query, expectedName);
    }

    [When("the other speaker searches for speakers matching {string} once {string} is found")]
    public async Task WhenTheOtherSpeakerSearchesOnceFound(string query, string expectedName)
    {
        state.SignInAsOtherSpeaker();
        await SearchUntilFound(query, expectedName);
    }

    [When(
        "the speaker searches for speakers matching {string} with page {int} and page size {int}"
    )]
    public async Task WhenTheSpeakerSearchesWithPaging(string query, int page, int pageSize)
    {
        state.SignInAsSpeaker();
        await Search(query, page, pageSize);
    }

    [When(
        "the speaker searches for speakers matching {string} with page {int} and page size {int} once {int} speakers are found"
    )]
    public async Task WhenTheSpeakerSearchesWithPagingOnceFound(
        string query,
        int page,
        int pageSize,
        int expectedTotalCount
    )
    {
        state.SignInAsSpeaker();

        await Eventually.Succeeds(
            async () =>
            {
                await Search(query, page, pageSize);
                return _result?.TotalCount == expectedTotalCount ? _result : null;
            },
            $"speaker search for '{query}' finding {expectedTotalCount} speakers"
        );
    }

    [When("the organizer searches for speakers matching {string}")]
    public async Task WhenTheOrganizerSearches(string query)
    {
        state.SignInAsOrganizer();
        await Search(query, 1, 20);
    }

    [When("an anonymous user searches for speakers matching {string}")]
    public async Task WhenAnAnonymousUserSearches(string query)
    {
        state.SignOut();
        await Search(query, 1, 20);
    }

    [Then("the search finds exactly {string}")]
    public void ThenTheSearchFindsExactly(string expectedName)
    {
        Assert.NotNull(_result);
        var speaker = Assert.Single(_result.Items);
        Assert.Equal(expectedName, $"{speaker.FirstName} {speaker.LastName}");
        Assert.Equal(1, _result.TotalCount);
    }

    [Then("the search finds the other speaker's id")]
    public void ThenTheSearchFindsTheOtherSpeakersId()
    {
        Assert.NotNull(_result);
        Assert.Equal(state.OtherSpeakerId, Assert.Single(_result.Items).Id);
    }

    [Then("the search reveals nothing but id and name")]
    public void ThenTheSearchRevealsNothingButIdAndName()
    {
        using var document = JsonDocument.Parse(_body);
        var item = document.RootElement.GetProperty("items")[0];
        var properties = item.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).Order();

        Assert.Equal(["firstname", "id", "lastname"], properties);
    }

    [Then("the search finds no speakers")]
    public void ThenTheSearchFindsNoSpeakers()
    {
        Assert.NotNull(_result);
        Assert.Empty(_result.Items);
        Assert.Equal(0, _result.TotalCount);
    }

    [Then("the search returns {int} speaker(s) out of {int}")]
    public void ThenTheSearchReturnsSpeakers(int expectedCount, int expectedTotalCount)
    {
        Assert.NotNull(_result);
        Assert.Equal(expectedCount, _result.Items.Count);
        Assert.Equal(expectedTotalCount, _result.TotalCount);
    }

    [Then("the speaker search is rejected with status {int}")]
    public void ThenTheSpeakerSearchIsRejectedWithStatus(int expectedStatusCode)
    {
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);
    }

    private async Task SearchUntilFound(string query, string expectedName)
    {
        await Eventually.Succeeds(
            async () =>
            {
                await Search(query, 1, 20);
                return
                    _result?.Items.Any(s => $"{s.FirstName} {s.LastName}" == expectedName) == true
                    ? _result
                    : null;
            },
            $"speaker search for '{query}' finding {expectedName}"
        );
    }

    private async Task Search(string query, int page, int pageSize)
    {
        state.LastResponse = await httpClient.GetAsync(
            $"/api/speakers?query={Uri.EscapeDataString(query)}&page={page}&pageSize={pageSize}"
        );

        _result = null;
        _body = string.Empty;
        if (state.LastResponse.StatusCode != HttpStatusCode.OK)
            return;

        _body = await state.LastResponse.Content.ReadAsStringAsync();
        _result = JsonSerializer.Deserialize<PagedResult<SearchSpeakersDto>>(
            _body,
            ResponseJsonOptions
        );
    }
}
