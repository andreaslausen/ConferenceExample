using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Talk.Application.CreateTalk;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetTalkById;
using ConferenceExample.Talk.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// The optional details of a talk: language, level and notes for the organizer. An empty text in a
/// step stands for "not stated".
/// </summary>
[Binding]
public class TalkDetailsSteps(HttpClient httpClient, ScenarioState state)
{
    private const string Abstract = "An overview of Domain-Driven Design";

    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Given(
        "the speaker has a talk titled {string} with the language {string}, the level {string} and the notes {string}"
    )]
    public async Task GivenTheSpeakerHasATalkWithDetails(
        string title,
        string language,
        string level,
        string notes
    )
    {
        await CreateTalk(title, language, level, notes);
        Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);
    }

    [When(
        "the speaker creates a talk titled {string} with the language {string}, the level {string} and the notes {string}"
    )]
    public async Task WhenTheSpeakerCreatesATalkWithDetails(
        string title,
        string language,
        string level,
        string notes
    )
    {
        await CreateTalk(title, language, level, notes);
    }

    [When("the speaker creates a talk titled {string} with notes of {int} characters")]
    public async Task WhenTheSpeakerCreatesATalkWithLongNotes(string title, int length)
    {
        await CreateTalk(title, "", "", new string('n', length));
    }

    [When(
        "the speaker changes the details of the talk to the language {string}, the level {string} and the notes {string}"
    )]
    public async Task WhenTheSpeakerChangesTheDetails(string language, string level, string notes)
    {
        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/talks/{state.TalkId}",
            new EditTalkDto(
                "Introduction to DDD",
                Abstract,
                [],
                language.Length == 0 ? null : language,
                level.Length == 0 ? null : level,
                notes.Length == 0 ? null : notes
            )
        );
    }

    [Then("the talk has the language {string}, the level {string} and the notes {string}")]
    public async Task ThenTheTalkHasTheDetails(string language, string level, string notes)
    {
        // Straight from the database — confirms the projection landed in MongoDB.
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkDocumentRepository>();
                var stored = await repository.GetById(state.TalkId);
                return
                    stored is not null
                    && (stored.Language ?? "") == language
                    && (stored.Level ?? "") == level
                    && (stored.OrganizerNotes ?? "") == notes
                    ? stored
                    : null;
            },
            $"Talk {state.TalkId} with the language '{language}', the level '{level}' and the notes '{notes}' in the database"
        );
        Assert.Equal(language, document.Language ?? "");

        // And through the API's own read path.
        state.SignInAsSpeaker();
        var talk = await GetTalk(language, level, notes);
        Assert.Equal(level, talk.Level ?? "");
    }

    [Then(
        "the other speaker can view the talk with the language {string}, the level {string} and the notes {string}"
    )]
    public async Task ThenTheOtherSpeakerCanViewTheDetails(
        string language,
        string level,
        string notes
    )
    {
        state.SignInAsOtherSpeaker();

        var talk = await GetTalk(language, level, notes);
        Assert.Contains(state.OtherSpeakerId, talk.CoSpeakerIds);
    }

    private Task<GetTalkByIdDto> GetTalk(string language, string level, string notes) =>
        Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/talks/{state.TalkId}");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadFromJsonAsync<GetTalkByIdDto>(
                    ResponseJsonOptions
                );
                return
                    body is not null
                    && (body.Language ?? "") == language
                    && (body.Level ?? "") == level
                    && (body.OrganizerNotes ?? "") == notes
                    ? body
                    : null;
            },
            $"GET /api/talks/{state.TalkId} returning the language '{language}', the level '{level}' and the notes '{notes}'"
        );

    private async Task CreateTalk(string title, string language, string level, string notes)
    {
        await SpeakerReplication.WaitUntilTalkContextKnows(state.SpeakerId);

        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/talks",
            new CreateTalkDto(
                title,
                Abstract,
                [],
                language.Length == 0 ? null : language,
                level.Length == 0 ? null : level,
                notes.Length == 0 ? null : notes
            )
        );

        if (state.LastResponse.StatusCode != HttpStatusCode.Created)
            return;

        var location = state.LastResponse.Headers.Location?.ToString()
            ?? throw new InvalidOperationException(
                "Talk creation response did not include a Location header."
            );
        state.TalkId = Guid.Parse(location.Split('/').Last());
    }
}
