using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.GetConferenceById;
using ConferenceExample.Conference.Application.UpdateConferenceDetails;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;
using ConferenceReadModelId = ConferenceExample.Conference.Domain.ConferenceManagement.ConferenceId;
using TalkConferenceId = ConferenceExample.Talk.Domain.ConferenceManagement.ConferenceId;
using TalkGuidV7 = ConferenceExample.Talk.Domain.ValueObjects.Ids.GuidV7;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Correcting a conference after its call for speakers was opened. The details are replaced as a
/// whole, so every correction sends the details the test conference was created with and changes
/// only what its step names.
/// </summary>
[Binding]
public class ConferenceCorrectionSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly DateTimeOffset OriginalStart = new(2099, 5, 18, 0, 0, 0, TimeSpan.Zero);

    [Given("the Talk context knows that the conference accepts submissions again")]
    public async Task GivenTheTalkContextKnowsThatTheConferenceAcceptsSubmissionsAgain() =>
        // The Talk context learns of the new deadline from the Conference context's event.
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var replica = scope.ServiceProvider.GetRequiredService<ISubmissionWindowReplica>();
                var closed = await replica.IsClosedForSubmissions(
                    new TalkConferenceId(new TalkGuidV7(state.ConferenceId)),
                    DateTimeOffset.UtcNow
                );
                return closed ? null : "open";
            },
            $"Conference {state.ConferenceId} being known as open for submissions in the Talk context"
        );

    [When("the organizer corrects the conference to the name {string}")]
    public async Task WhenTheOrganizerCorrectsTheNameTo(string name) =>
        await Correct(Details(name: name));

    [When("the organizer moves the conference to {string} - {string}")]
    public async Task WhenTheOrganizerMovesTheConferenceTo(string start, string end) =>
        await Correct(Details(DateTimeOffset.Parse(start), DateTimeOffset.Parse(end)));

    [When("the organizer corrects the conference to start yesterday")]
    public async Task WhenTheOrganizerCorrectsTheConferenceToStartYesterday()
    {
        var yesterday = DateTimeOffset.UtcNow.AddDays(-1);
        await Correct(Details(yesterday, yesterday.AddDays(1)));
    }

    [When(
        "the organizer corrects the conference to the name {string}, the venue {string} in {string} and the dates {string} - {string}"
    )]
    public async Task WhenTheOrganizerCorrectsNameVenueAndDates(
        string name,
        string locationName,
        string city,
        string start,
        string end
    ) =>
        await Correct(
            Details(
                DateTimeOffset.Parse(start),
                DateTimeOffset.Parse(end),
                name,
                locationName,
                city
            )
        );

    [When(
        "the organizer corrects the conference to the description {string}, the website {string}, the speaker notes {string} and the submission deadline {string}"
    )]
    public async Task WhenTheOrganizerCorrectsTheCallDetails(
        string description,
        string website,
        string speakerNotes,
        string submissionDeadline
    ) =>
        await Correct(
            Details(
                description: description,
                website: website,
                speakerNotes: speakerNotes,
                submissionDeadline: DateTimeOffset.Parse(submissionDeadline)
            )
        );

    [When("the organizer moves the submission deadline to {string}")]
    public async Task WhenTheOrganizerMovesTheSubmissionDeadlineTo(string submissionDeadline) =>
        await Correct(Details(submissionDeadline: DateTimeOffset.Parse(submissionDeadline)));

    [When("the organizer corrects the conference to a submission deadline of {int} hours ago")]
    public async Task WhenTheOrganizerCorrectsTheDeadlineToThePast(int hours) =>
        await Correct(Details(submissionDeadline: DateTimeOffset.UtcNow.AddHours(-hours)));

    [Then(
        "the conference details eventually show {string} at the venue {string} in {string} from {string} to {string}"
    )]
    public async Task ThenTheConferenceDetailsEventuallyShow(
        string name,
        string locationName,
        string city,
        string start,
        string end
    )
    {
        var expectedStart = DateTimeOffset.Parse(start);
        var expectedEnd = DateTimeOffset.Parse(end);

        // Persisted state: the conference read model in MongoDB.
        var readModel = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<IConferenceReadModelRepository>();
                var result = await repository.GetById(
                    new ConferenceReadModelId(new GuidV7(state.ConferenceId))
                );
                return
                    result.IsSuccess
                    && result.Value.Name == name
                    && result.Value.LocationName == locationName
                    && result.Value.City == city
                    && result.Value.Start == expectedStart
                    && result.Value.End == expectedEnd
                    ? result.Value
                    : null;
            },
            $"Conference {state.ConferenceId} read model showing {name} at {locationName} in {city} from {start} to {end}"
        );
        Assert.Equal(name, readModel.Name);

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        var details = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var dto = await response.Content.ReadFromJsonAsync<GetConferenceByIdDto>(
                    ResponseJsonOptions
                );
                return
                    dto is not null
                    && dto.Name == name
                    && dto.LocationName == locationName
                    && dto.City == city
                    && dto.StartDate == expectedStart
                    && dto.EndDate == expectedEnd
                    ? dto
                    : null;
            },
            $"GET /api/conferences/{state.ConferenceId} showing {name} at {locationName} in {city} from {start} to {end}"
        );
        Assert.Equal(state.ConferenceId, details.Id);
    }

    private async Task Correct(UpdateConferenceDetailsDto dto)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/details",
            dto
        );
    }

    private static UpdateConferenceDetailsDto Details(
        DateTimeOffset? start = null,
        DateTimeOffset? end = null,
        string name = "Test Conference",
        string locationName = "Test Location",
        string city = "Test City",
        string? description = null,
        string? website = null,
        string? speakerNotes = null,
        DateTimeOffset? submissionDeadline = null
    ) =>
        new()
        {
            Name = name,
            Start = start ?? OriginalStart,
            End = end ?? OriginalStart.AddDays(1),
            LocationName = locationName,
            Street = "123 Test St",
            City = city,
            State = "Test State",
            PostalCode = "12345",
            Country = "Test Country",
            Description = description,
            Website = website,
            SpeakerNotes = speakerNotes,
            SubmissionDeadline = submissionDeadline,
        };
}
