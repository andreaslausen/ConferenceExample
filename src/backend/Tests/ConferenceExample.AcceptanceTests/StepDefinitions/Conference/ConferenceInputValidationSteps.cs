using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.CreateConference;
using ConferenceExample.Conference.Application.DefineTalkType;
using ConferenceExample.Conference.Application.RenameConference;
using ConferenceExample.Conference.Application.UpdateConferenceDetails;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Input the API refuses: unrealistic talk type durations, conference dates and deadlines that
/// make no sense, and names an organizer already uses.
/// </summary>
[Binding]
public class ConferenceInputValidationSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static DateTimeOffset Today =>
        new(
            DateTimeOffset.UtcNow.Year,
            DateTimeOffset.UtcNow.Month,
            DateTimeOffset.UtcNow.Day,
            0,
            0,
            0,
            TimeSpan.Zero
        );

    private readonly Dictionary<string, Guid> _conferencesByName = [];
    private DateTimeOffset _passedStart;

    [Given("the organizer has created a conference named {string}")]
    public async Task GivenTheOrganizerHasCreatedAConferenceNamed(string name)
    {
        state.SignInAsOrganizer();
        await CreateAndAwaitProjection(name);
    }

    [Given("the other organizer has created a conference named {string}")]
    public async Task GivenTheOtherOrganizerHasCreatedAConferenceNamed(string name)
    {
        state.SignInAsOtherOrganizer();
        await CreateAndAwaitProjection(name);
        state.SignInAsOrganizer();
    }

    [Given("a conference exists that started ten days ago")]
    public async Task GivenAConferenceExistsThatStartedTenDaysAgo()
    {
        // Dates in the past are refused, so the conference is created while the API's clock is
        // set back by a month; afterwards its dates lie in the past.
        _passedStart = Today.AddDays(-10);
        var clock = AcceptanceTestEnvironment.Factory.Clock;
        clock.Shift(TimeSpan.FromDays(-30));
        try
        {
            state.SignInAsOrganizer();
            state.LastResponse = await httpClient.PostAsJsonAsync(
                "/api/conferences",
                new CreateConferenceDto
                {
                    Name = "Past Conference",
                    Start = _passedStart,
                    End = _passedStart.AddDays(1),
                }
            );
            Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);
            await StoreCreatedConference();
        }
        finally
        {
            clock.Reset();
        }
    }

    [When(
        "the organizer defines the talk type {string} with a duration of {int} minutes for the conference"
    )]
    public async Task WhenTheOrganizerDefinesATalkTypeWithADuration(string name, int minutes)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talk-types",
            new DefineTalkTypeDto(name, minutes)
        );
    }

    [When("the organizer creates a conference named {string} that started yesterday")]
    public async Task WhenTheOrganizerCreatesAConferenceThatStartedYesterday(string name) =>
        await CreateConference(name, Today.AddDays(-1), Today);

    [When("the organizer creates a conference named {string} that starts today")]
    public async Task WhenTheOrganizerCreatesAConferenceThatStartsToday(string name) =>
        await CreateConference(name, Today, Today.AddDays(1));

    [When("the organizer creates a conference named {string} that starts next month")]
    public async Task WhenTheOrganizerCreatesAConferenceThatStartsNextMonth(string name) =>
        await CreateConference(name, Today.AddMonths(1), Today.AddMonths(1).AddDays(1));

    [When(
        "the organizer creates a conference named {string} with a submission deadline of {int} hours ago"
    )]
    public async Task WhenTheOrganizerCreatesAConferenceWithADeadlineInThePast(
        string name,
        int hours
    ) => await CreateConference(name, deadline: DateTimeOffset.UtcNow.AddHours(-hours));

    [When(
        "the organizer creates a conference named {string} starting on {string} with a submission deadline of {string}"
    )]
    public async Task WhenTheOrganizerCreatesAConferenceWithADeadline(
        string name,
        string start,
        string deadline
    ) =>
        await CreateConference(
            name,
            DateTimeOffset.Parse(start),
            DateTimeOffset.Parse(start).AddDays(1),
            DateTimeOffset.Parse(deadline)
        );

    [When("the organizer moves the conference to yesterday")]
    public async Task WhenTheOrganizerMovesTheConferenceToYesterday() =>
        await UpdateDetails("Test Conference", Today.AddDays(-1), Today);

    [When("the organizer updates the conference with a submission deadline of {int} hours ago")]
    public async Task WhenTheOrganizerUpdatesTheConferenceWithADeadlineInThePast(int hours) =>
        await UpdateDetails("Test Conference", deadline: DateTimeOffset.UtcNow.AddHours(-hours));

    [When(
        "the organizer updates the conference with the submission deadline {string} although it starts on {string}"
    )]
    public async Task WhenTheOrganizerUpdatesTheConferenceWithADeadlineAfterTheStart(
        string deadline,
        string start
    ) =>
        await UpdateDetails(
            "Test Conference",
            DateTimeOffset.Parse(start),
            DateTimeOffset.Parse(start).AddDays(1),
            DateTimeOffset.Parse(deadline)
        );

    [When("the organizer renames the past conference and keeps its dates")]
    public async Task WhenTheOrganizerRenamesThePastConferenceAndKeepsItsDates() =>
        await UpdateDetails("Renamed Past Conference", _passedStart, _passedStart.AddDays(1));

    [When("the organizer moves the past conference by a day")]
    public async Task WhenTheOrganizerMovesThePastConferenceByADay() =>
        await UpdateDetails("Past Conference", _passedStart.AddDays(1), _passedStart.AddDays(2));

    [When("the organizer renames the conference {string} to {string}")]
    public async Task WhenTheOrganizerRenamesTheConference(string name, string newName)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{_conferencesByName[name]}/name",
            new RenameConferenceDto { Name = newName }
        );
    }

    [When("the organizer updates the details of the conference {string} with the name {string}")]
    public async Task WhenTheOrganizerUpdatesTheDetailsOfTheConference(string name, string newName)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{_conferencesByName[name]}/details",
            new UpdateConferenceDetailsDto { Name = newName }
        );
    }

    [When("the other organizer creates a conference named {string}")]
    public async Task WhenTheOtherOrganizerCreatesAConferenceNamed(string name)
    {
        state.SignInAsOtherOrganizer();
        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/conferences",
            new CreateConferenceDto { Name = name }
        );
    }

    [Then("the conference request succeeds with status {int}")]
    public void ThenTheConferenceRequestSucceedsWithStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then("the conference request is refused with the reason {string}")]
    public async Task ThenTheConferenceRequestIsRefusedWithTheReason(string expected)
    {
        var problem = await state.LastResponse.Content.ReadFromJsonAsync<JsonElement>(
            ResponseJsonOptions
        );
        Assert.Contains(
            expected,
            problem.GetProperty("detail").GetString(),
            StringComparison.OrdinalIgnoreCase
        );
    }

    private async Task CreateConference(
        string name,
        DateTimeOffset? start = null,
        DateTimeOffset? end = null,
        DateTimeOffset? deadline = null
    )
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/conferences",
            new CreateConferenceDto
            {
                Name = name,
                Start = start,
                End = end,
                SubmissionDeadline = deadline,
            }
        );
        if (state.LastResponse.StatusCode == HttpStatusCode.Created)
        {
            await StoreCreatedConference();
        }
    }

    private async Task UpdateDetails(
        string name,
        DateTimeOffset? start = null,
        DateTimeOffset? end = null,
        DateTimeOffset? deadline = null
    )
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/details",
            new UpdateConferenceDetailsDto
            {
                Name = name,
                Start = start,
                End = end,
                SubmissionDeadline = deadline,
            }
        );
    }

    private async Task StoreCreatedConference()
    {
        var created = await state.LastResponse.Content.ReadFromJsonAsync<ConferenceCreatedDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(created);
        state.ConferenceId = created.Id;
        _conferencesByName[created.Name] = created.Id;
    }

    // Names are checked against the read model, which is projected a moment after the conference
    // is created; the scenario waits for it like a person would between two requests.
    private async Task CreateAndAwaitProjection(string name)
    {
        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/conferences",
            new CreateConferenceDto { Name = name }
        );
        Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);
        await StoreCreatedConference();

        var id = state.ConferenceId;
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<IConferenceReadModelRepository>();
                var result = await repository.GetById(new ConferenceId(new GuidV7(id)));
                return result.IsSuccess ? result.Value : null;
            },
            $"Conference {id} reaching the read model"
        );
    }
}
