using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.ChangeConferenceStatus;
using ConferenceExample.Conference.Application.CreateConference;
using ConferenceExample.Conference.Application.DefineTalkType;
using ConferenceExample.Conference.Application.UpdateConferenceDetails;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

[Binding]
public class ConferenceSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Given("a conference exists")]
    public async Task GivenAConferenceExists()
    {
        await CreateConferenceWithTalkType();

        var statusResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/status",
            new ChangeConferenceStatusDto { Status = ConferenceStatus.CallForSpeakers }
        );
        Assert.Equal(HttpStatusCode.NoContent, statusResponse.StatusCode);

        state.SignOut();
    }

    [Given("another conference named {string} exists that is accepting submissions")]
    public async Task GivenAnotherConferenceExistsThatIsAcceptingSubmissions(string name)
    {
        await CreateConferenceWithTalkType(name);

        var statusResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/status",
            new ChangeConferenceStatusDto { Status = ConferenceStatus.CallForSpeakers }
        );
        Assert.Equal(HttpStatusCode.NoContent, statusResponse.StatusCode);

        state.SignOut();
    }

    [Given("a conference exists whose submission deadline ended an hour ago")]
    public async Task GivenAConferenceExistsWhoseSubmissionDeadlineEnded()
    {
        // A deadline in the past is refused, so the conference is created while the API's clock
        // is set back and the deadline still lies ahead.
        var clock = AcceptanceTestEnvironment.Factory.Clock;
        clock.Shift(TimeSpan.FromHours(-2));
        try
        {
            await CreateOpenConference(submissionDeadline: DateTimeOffset.UtcNow.AddHours(-1));
        }
        finally
        {
            clock.Reset();
        }
    }

    [Given("a conference exists whose submission deadline ends in an hour")]
    public async Task GivenAConferenceExistsWhoseSubmissionDeadlineEndsInAnHour() =>
        await CreateOpenConference(submissionDeadline: DateTimeOffset.UtcNow.AddHours(1));

    [Given(
        "a conference exists with the description {string}, the website {string} and the speaker notes {string}"
    )]
    public async Task GivenAConferenceExistsWithCallDetails(
        string description,
        string website,
        string speakerNotes
    ) =>
        await CreateOpenConference(
            description: description,
            website: website,
            speakerNotes: speakerNotes
        );

    [Given("the API's clock is set back by {int} hours")]
    public void GivenTheApisClockIsSetBack(int hours) =>
        AcceptanceTestEnvironment.Factory.Clock.Shift(TimeSpan.FromHours(-hours));

    [Given("a conference exists that is not yet accepting submissions")]
    public async Task GivenAConferenceExistsThatIsNotYetAcceptingSubmissions()
    {
        // Left in Draft status on purpose — the conference exists but isn't accepting talk
        // submissions yet.
        await CreateConferenceWithTalkType();

        state.SignOut();
    }

    [Given("another conference named {string} exists that is not yet accepting submissions")]
    public async Task GivenAnotherConferenceExistsThatIsNotYetAcceptingSubmissions(string name)
    {
        // An organizer's conferences have different names, so a scenario that needs a second
        // conference has to name it.
        await CreateConferenceWithTalkType(name);

        state.SignOut();
    }

    [When("the organizer creates a conference named {string} without any other details")]
    public async Task WhenTheOrganizerCreatesAConferenceWithoutAnyOtherDetails(string name) =>
        await CreateConference(new CreateConferenceDto { Name = name });

    [When("the organizer creates a conference named {string} at the venue {string}")]
    public async Task WhenTheOrganizerCreatesAConferenceAtTheVenue(
        string name,
        string locationName
    ) =>
        await CreateConference(
            new CreateConferenceDto { Name = name, LocationName = locationName }
        );

    [When(
        "the organizer creates a conference named {string} with the description {string}, the website {string}, the speaker notes {string} and the submission deadline {string}"
    )]
    public async Task WhenTheOrganizerCreatesAConferenceWithCallDetails(
        string name,
        string description,
        string website,
        string speakerNotes,
        string submissionDeadline
    ) =>
        await CreateConference(
            new CreateConferenceDto
            {
                Name = name,
                Description = description,
                Website = website,
                SpeakerNotes = speakerNotes,
                SubmissionDeadline = DateTimeOffset.Parse(submissionDeadline),
            }
        );

    [When("the organizer creates a conference named {string} with the website {string}")]
    public async Task WhenTheOrganizerCreatesAConferenceWithTheWebsite(
        string name,
        string website
    ) => await CreateConference(new CreateConferenceDto { Name = name, Website = website });

    [When(
        "the organizer updates the conference with the description {string}, the website {string}, the speaker notes {string} and the submission deadline {string}"
    )]
    public async Task WhenTheOrganizerUpdatesTheConferenceWithCallDetails(
        string description,
        string website,
        string speakerNotes,
        string submissionDeadline
    ) =>
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto
            {
                Name = "Test Conference",
                Description = description,
                Website = website,
                SpeakerNotes = speakerNotes,
                SubmissionDeadline = DateTimeOffset.Parse(submissionDeadline),
            }
        );

    [When("the organizer updates the conference with the website {string}")]
    public async Task WhenTheOrganizerUpdatesTheConferenceWithTheWebsite(string website) =>
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto { Name = "Test Conference", Website = website }
        );

    [When("the organizer updates the conference with a description that is too long")]
    public async Task WhenTheOrganizerUpdatesTheConferenceWithATooLongDescription() =>
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto
            {
                Name = "Test Conference",
                Description = new string('x', 4001),
            }
        );

    [When(
        "the organizer updates the conference with a blank description, website and speaker notes"
    )]
    public async Task WhenTheOrganizerUpdatesTheConferenceWithBlankCallDetails() =>
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto
            {
                Name = "Test Conference",
                Description = "   ",
                Website = "  ",
                SpeakerNotes = "",
            }
        );

    [When("the organizer updates the conference with only its name")]
    public async Task WhenTheOrganizerUpdatesTheConferenceWithOnlyItsName() =>
        await UpdateConferenceDetails(new UpdateConferenceDetailsDto { Name = "Test Conference" });

    [When("the organizer creates a conference with the name {string}")]
    public async Task WhenTheOrganizerCreatesAConferenceWithTheName(string name) =>
        await CreateConference(new CreateConferenceDto { Name = name });

    [When(
        "the organizer creates a conference named {string} that starts next month but has no end"
    )]
    public async Task WhenTheOrganizerCreatesAConferenceWithAStartButNoEnd(string name) =>
        await CreateConference(
            new CreateConferenceDto { Name = name, Start = DateTimeOffset.UtcNow.AddMonths(1) }
        );

    [When("the organizer creates a conference named {string} that ends before it starts")]
    public async Task WhenTheOrganizerCreatesAConferenceThatEndsBeforeItStarts(string name) =>
        await CreateConference(
            new CreateConferenceDto
            {
                Name = name,
                Start = DateTimeOffset.UtcNow.AddMonths(1),
                End = DateTimeOffset.UtcNow.AddMonths(1).AddDays(-1),
            }
        );

    [When("the organizer updates the conference so that it ends before it starts")]
    public async Task WhenTheOrganizerUpdatesTheConferenceSoThatItEndsBeforeItStarts() =>
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto
            {
                Name = "Test Conference",
                Start = DateTimeOffset.UtcNow.AddMonths(2),
                End = DateTimeOffset.UtcNow.AddMonths(2).AddDays(-1),
            }
        );

    [When("the organizer updates the conference so that it starts but has no end")]
    public async Task WhenTheOrganizerUpdatesTheConferenceSoThatItHasAStartButNoEnd() =>
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto
            {
                Name = "Test Conference",
                Start = DateTimeOffset.UtcNow.AddMonths(3),
            }
        );

    [When("the organizer updates the conference so that it ends but has no start")]
    public async Task WhenTheOrganizerUpdatesTheConferenceSoThatItHasAnEndButNoStart() =>
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto
            {
                Name = "Test Conference",
                End = DateTimeOffset.UtcNow.AddMonths(3),
            }
        );

    [When("the organizer removes both dates of the conference")]
    public async Task WhenTheOrganizerRemovesBothDatesOfTheConference()
    {
        await UpdateConferenceDetails(
            new UpdateConferenceDetailsDto
            {
                Name = "Test Conference",
                LocationName = "Test Location",
            }
        );
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [When("the organizer defines the talk type {string} for the conference")]
    public async Task WhenTheOrganizerDefinesATalkType(string name)
    {
        state.SignInAsOrganizer();
        var response = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talk-types",
            new DefineTalkTypeDto(name, 30)
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Given("the organizer closes the call for speakers")]
    [When("the organizer closes the call for speakers")]
    public async Task WhenTheOrganizerClosesTheCallForSpeakers()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/status",
            new ChangeConferenceStatusDto { Status = ConferenceStatus.CallForSpeakersClosed }
        );
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [When("the organizer opens the call for speakers")]
    public async Task WhenTheOrganizerOpensTheCallForSpeakers()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/status",
            new ChangeConferenceStatusDto { Status = ConferenceStatus.CallForSpeakers }
        );
    }

    [Then("the conference is created")]
    public void ThenTheConferenceIsCreated() =>
        Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);

    private async Task UpdateConferenceDetails(UpdateConferenceDetailsDto dto)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/details",
            dto
        );
    }

    private async Task CreateConference(CreateConferenceDto dto)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PostAsJsonAsync("/api/conferences", dto);

        if (state.LastResponse.StatusCode == HttpStatusCode.Created)
        {
            var conference =
                await state.LastResponse.Content.ReadFromJsonAsync<ConferenceCreatedDto>(
                    ResponseJsonOptions
                );
            Assert.NotNull(conference);
            state.ConferenceId = conference.Id;
        }
    }

    private async Task CreateOpenConference(
        string? description = null,
        string? website = null,
        string? speakerNotes = null,
        DateTimeOffset? submissionDeadline = null
    )
    {
        await CreateConferenceWithTalkType(
            "Test Conference",
            description,
            website,
            speakerNotes,
            submissionDeadline
        );

        var statusResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/status",
            new ChangeConferenceStatusDto { Status = ConferenceStatus.CallForSpeakers }
        );
        Assert.Equal(HttpStatusCode.NoContent, statusResponse.StatusCode);

        state.SignOut();
    }

    // Far in the future, so the fixtures stay valid however long the suite lives: conferences
    // cannot start in the past.
    private static readonly DateTimeOffset ConferenceStart = new(
        2099,
        5,
        18,
        0,
        0,
        0,
        TimeSpan.Zero
    );

    private async Task CreateConferenceWithTalkType(
        string name = "Test Conference",
        string? description = null,
        string? website = null,
        string? speakerNotes = null,
        DateTimeOffset? submissionDeadline = null
    )
    {
        state.SignInAsOrganizer();

        var createResponse = await httpClient.PostAsJsonAsync(
            "/api/conferences",
            new CreateConferenceDto
            {
                Name = name,
                Start = ConferenceStart,
                End = ConferenceStart.AddDays(1),
                LocationName = "Test Location",
                Street = "123 Test St",
                City = "Test City",
                State = "Test State",
                PostalCode = "12345",
                Country = "Test Country",
                Description = description,
                Website = website,
                SpeakerNotes = speakerNotes,
                SubmissionDeadline = submissionDeadline,
            }
        );
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var conference = await createResponse.Content.ReadFromJsonAsync<ConferenceCreatedDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(conference);
        state.ConferenceId = conference.Id;

        var talkTypeResponse = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talk-types",
            new DefineTalkTypeDto("Session", 30)
        );
        Assert.Equal(HttpStatusCode.Created, talkTypeResponse.StatusCode);

        var talkType = await talkTypeResponse.Content.ReadFromJsonAsync<TalkTypeDefinedDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(talkType);
        state.TalkTypeId = talkType.TalkTypeId;
        state.TalkTypeIds["Session"] = talkType.TalkTypeId;
    }
}
