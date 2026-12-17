using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Authentication;
using ConferenceExample.Speaker.Application.CreateSpeakerProfile;
using ConferenceExample.Speaker.Application.GetMyProfile;
using ConferenceExample.Speaker.Application.GetSpeakerById;
using ConferenceExample.Speaker.Application.UpdateSpeakerProfile;
using ConferenceExample.Speaker.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Speaker;

[Binding]
public class SpeakerSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private Guid _speakerId;

    [Given("an organizer is registered")]
    public async Task GivenAnOrganizerIsRegistered()
    {
        state.OrganizerToken = await Register(UserRole.Organizer);
    }

    [Given("another organizer is registered")]
    public async Task GivenAnotherOrganizerIsRegistered()
    {
        state.OtherOrganizerToken = await Register(UserRole.Organizer);
    }

    [Given("a speaker is registered")]
    public async Task GivenASpeakerIsRegistered()
    {
        state.SpeakerToken = await Register(UserRole.Speaker);
    }

    [Given("another speaker is registered")]
    public async Task GivenAnotherSpeakerIsRegistered()
    {
        state.OtherSpeakerToken = await Register(UserRole.Speaker);
    }

    [Given("the speaker has a profile")]
    public async Task GivenTheSpeakerHasAProfile()
    {
        state.SignInAsSpeaker();
        _speakerId = await CreateProfile("Jane", "Doe", "Test speaker biography.");
        state.SpeakerId = _speakerId;
    }

    [Given("the other speaker has a profile")]
    public async Task GivenTheOtherSpeakerHasAProfile()
    {
        state.SignInAsOtherSpeaker();
        state.OtherSpeakerId = await CreateProfile("John", "Smith", "Another speaker biography.");
    }

    [Given("{int} further speakers with profiles are registered")]
    [Given("{int} further speaker with a profile is registered")]
    public async Task GivenFurtherSpeakersWithProfilesAreRegistered(int count)
    {
        for (var i = 1; i <= count; i++)
        {
            var token = await Register(UserRole.Speaker);
            state.FurtherSpeakers.Add((token, Guid.Empty));
            state.SignInAsFurtherSpeaker(state.FurtherSpeakers.Count);

            var speakerId = await CreateProfile($"Further{i}", "Speaker", "Further biography.");
            state.FurtherSpeakers[^1] = (token, speakerId);
        }
    }

    [When("the speaker creates a profile named {string} {string}")]
    public async Task WhenTheSpeakerCreatesAProfile(string firstName, string lastName)
    {
        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/speakers/profile",
            new CreateSpeakerProfileDto(firstName, lastName, "Test speaker biography.")
        );

        if (state.LastResponse.StatusCode != HttpStatusCode.Created)
            return;

        var created = await state.LastResponse.Content.ReadFromJsonAsync<SpeakerProfileCreatedDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(created);
        _speakerId = created.SpeakerId;
    }

    [When(
        "the speaker creates a profile with the company {string}, the website {string} and the links {string}"
    )]
    public async Task WhenTheSpeakerCreatesAProfileWithDetails(
        string company,
        string website,
        string links
    )
    {
        await SaveProfile(HttpMethod.Post, company, website, SplitLinks(links));
    }

    [Given(
        "the speaker has a profile with the company {string}, the website {string} and the links {string}"
    )]
    public async Task GivenTheSpeakerHasAProfileWithDetails(
        string company,
        string website,
        string links
    )
    {
        await SaveProfile(HttpMethod.Post, company, website, SplitLinks(links));
        Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);
        await AssertProfileDetails(company.Trim(), website.Trim(), SplitLinks(links), _speakerId);
    }

    [When("the speaker creates a profile with a website of {int} characters")]
    public async Task WhenTheSpeakerCreatesAProfileWithALongWebsite(int length)
    {
        await SaveProfile(HttpMethod.Post, "", LongWebsite(length), []);
    }

    [When("the speaker creates a profile with a company of {int} characters")]
    public async Task WhenTheSpeakerCreatesAProfileWithALongCompany(int length)
    {
        await SaveProfile(HttpMethod.Post, new string('c', length), "", []);
    }

    [When(
        "the speaker updates their profile with the company {string}, the website {string} and the links {string}"
    )]
    public async Task WhenTheSpeakerUpdatesTheirProfileWithDetails(
        string company,
        string website,
        string links
    )
    {
        await SaveProfile(HttpMethod.Put, company, website, SplitLinks(links));
    }

    [Given("the other speaker has a profile with the company {string} and the website {string}")]
    public async Task GivenTheOtherSpeakerHasAProfileWithDetails(string company, string website)
    {
        state.SignInAsOtherSpeaker();
        state.OtherSpeakerId = await CreateProfile(
            "John",
            "Smith",
            "Another speaker biography.",
            company,
            website
        );
    }

    [When("the speaker asks for their own profile")]
    public async Task WhenTheSpeakerAsksForTheirOwnProfile()
    {
        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.GetAsync("/api/speakers/profile");
    }

    [Then("the answer is empty with status {int}")]
    public async Task ThenTheAnswerIsEmptyWithStatus(int expectedStatusCode)
    {
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);
        Assert.Empty(await state.LastResponse.Content.ReadAsStringAsync());
    }

    [When("the speaker creates a second profile")]
    public async Task WhenTheSpeakerCreatesASecondProfile()
    {
        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/speakers/profile",
            new CreateSpeakerProfileDto("Jane", "Doe", "Test speaker biography.")
        );
    }

    [When("the speaker renames their profile to {string} {string}")]
    public async Task WhenTheSpeakerRenamesTheirProfile(string firstName, string lastName)
    {
        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            "/api/speakers/profile",
            new UpdateSpeakerProfileDto(firstName, lastName, "Updated speaker biography.")
        );
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [Then("the profile is stored for {string} {string}")]
    public async Task ThenTheProfileIsStoredFor(string firstName, string lastName)
    {
        // Straight from the database — confirms the projection actually landed in MongoDB.
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ISpeakerDocumentRepository>();
                var stored = await repository.GetById(_speakerId);
                return stored?.FirstName == firstName && stored.LastName == lastName
                    ? stored
                    : null;
            },
            $"Speaker profile {firstName} {lastName}"
        );
        Assert.Equal(firstName, document.FirstName);
        Assert.Equal(lastName, document.LastName);

        // And through the API's own read path — routing, controller and DTO mapping.
        state.SignInAsSpeaker();
        var profile = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync("/api/speakers/profile");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadFromJsonAsync<GetMyProfileDto>(
                    ResponseJsonOptions
                );
                return body?.FirstName == firstName ? body : null;
            },
            $"GET /api/speakers/profile returning {firstName} {lastName}"
        );
        Assert.Equal(firstName, profile.FirstName);
        Assert.Equal(lastName, profile.LastName);
    }

    [Then("the profile has the company {string}, the website {string} and the links {string}")]
    public async Task ThenTheProfileHasDetails(string company, string website, string links)
    {
        await AssertProfileDetails(company.Trim(), website.Trim(), SplitLinks(links), _speakerId);
    }

    [Then("the profile has a website of {int} characters")]
    public async Task ThenTheProfileHasALongWebsite(int length)
    {
        await AssertProfileDetails("", LongWebsite(length), [], _speakerId);
    }

    [Then("the profile has a company of {int} characters")]
    public async Task ThenTheProfileHasALongCompany(int length)
    {
        await AssertProfileDetails(new string('c', length), "", [], _speakerId);
    }

    [Then(
        "the other speaker eventually sees the profile of the speaker with the company {string}, the website {string} and the links {string}"
    )]
    public async Task ThenTheOtherSpeakerSeesTheProfile(
        string company,
        string website,
        string links
    )
    {
        state.SignInAsOtherSpeaker();

        var profile = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/speakers/{_speakerId}");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadFromJsonAsync<GetSpeakerByIdDto>(
                    ResponseJsonOptions
                );
                return body?.Company == company ? body : null;
            },
            $"GET /api/speakers/{_speakerId} returning the company {company}"
        );

        Assert.Equal(website, profile.Website ?? "");
        Assert.Equal(SplitLinks(links), profile.Links);
    }

    [Then("the speaker profile id differs from the account id")]
    public async Task ThenTheSpeakerProfileIdDiffersFromTheAccountId()
    {
        // The two identities are deliberately separate so one account can hold several role
        // profiles later on.
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ISpeakerDocumentRepository>();
                return await repository.GetById(_speakerId);
            },
            $"Speaker profile {_speakerId}"
        );

        Assert.NotEqual(document.Id, document.UserId);
    }

    [Then("the profile request is rejected with status {int}")]
    public void ThenTheProfileRequestIsRejectedWithStatus(int expectedStatusCode)
    {
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);
    }

    // An empty company or web site means "not stated", an empty list of links "none".
    private async Task SaveProfile(
        HttpMethod method,
        string company,
        string website,
        List<string> links
    )
    {
        state.SignInAsSpeaker();

        var body = new
        {
            FirstName = "Jane",
            LastName = "Doe",
            Biography = "Test speaker biography.",
            Company = company,
            Website = website,
            Links = links,
        };
        state.LastResponse = await httpClient.SendAsync(
            new HttpRequestMessage(method, "/api/speakers/profile")
            {
                Content = JsonContent.Create(body),
            }
        );

        if (method != HttpMethod.Post || state.LastResponse.StatusCode != HttpStatusCode.Created)
            return;

        var created = await state.LastResponse.Content.ReadFromJsonAsync<SpeakerProfileCreatedDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(created);
        _speakerId = created.SpeakerId;
        state.SpeakerId = created.SpeakerId;
    }

    private async Task AssertProfileDetails(
        string company,
        string website,
        List<string> links,
        Guid speakerId
    )
    {
        // Straight from the database — confirms the projection actually landed in MongoDB.
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ISpeakerDocumentRepository>();
                var stored = await repository.GetById(speakerId);
                return
                    stored is not null
                    && (stored.Company ?? "") == company
                    && (stored.Website ?? "") == website
                    && stored.Links.SequenceEqual(links)
                    ? stored
                    : null;
            },
            $"Speaker profile {speakerId} with the company '{company}' and website '{website}'"
        );
        Assert.Equal(links, document.Links);

        // And through the API's own read path — routing, controller and DTO mapping.
        state.SignInAsSpeaker();
        var profile = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync("/api/speakers/profile");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadFromJsonAsync<GetMyProfileDto>(
                    ResponseJsonOptions
                );
                return
                    body is not null
                    && (body.Company ?? "") == company
                    && (body.Website ?? "") == website
                    && body.Links.SequenceEqual(links)
                    ? body
                    : null;
            },
            $"GET /api/speakers/profile returning the company '{company}'"
        );
        Assert.Equal(links, profile.Links);
    }

    private static List<string> SplitLinks(string links) =>
        links.Trim().Length == 0 ? [] : links.Split(", ").ToList();

    private static string LongWebsite(int length) =>
        "https://example.com/" + new string('a', length - "https://example.com/".Length);

    private Task<Guid> CreateProfile(string firstName, string lastName, string biography) =>
        CreateProfile(firstName, lastName, biography, null, null);

    private async Task<Guid> CreateProfile(
        string firstName,
        string lastName,
        string biography,
        string? company,
        string? website
    )
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/speakers/profile",
            new CreateSpeakerProfileDto(firstName, lastName, biography, company, website)
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<SpeakerProfileCreatedDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(created);

        // "Has a profile" is a precondition, so wait until it is projected: whether the account
        // already has a profile (a second one, an update) is decided from that projection.
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ISpeakerDocumentRepository>();
                return await repository.GetById(created.SpeakerId);
            },
            $"Speaker profile {created.SpeakerId}"
        );

        return created.SpeakerId;
    }

    private async Task<string> Register(UserRole role)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequestDto(
                $"{Guid.CreateVersion7():N}@test.com",
                "Passw0rd!1",
                role,
                role == UserRole.Organizer
                    ? AcceptanceTestWebApplicationFactory.TestOrganizerInvitationCode
                    : null
            )
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<RegisterResponseDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(result);
        return result.Token;
    }
}
