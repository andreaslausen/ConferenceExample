using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetAllConferences;
using ConferenceExample.Conference.Application.GetConferenceById;
using ConferenceExample.Conference.Application.GetConferenceProgram;
using ConferenceExample.Conference.Application.GetConferenceSchedule;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using ConferenceExample.Conference.Application.GetConferenceTalkTypes;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// The conference queries and the commands that feed them (accepting and scheduling talks).
/// Query handlers read from projections, so every assertion on projected state polls, and checks
/// both the read model in the database and the API response.
/// </summary>
[Binding]
public class ConferenceQuerySteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the organizer requests the conference details")]
    public async Task WhenTheOrganizerRequestsTheConferenceDetails()
    {
        await WaitUntilConferenceIsProjected();
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}");
    }

    [When("the speaker requests the conference details")]
    public async Task WhenTheSpeakerRequestsTheConferenceDetails()
    {
        await WaitUntilConferenceIsProjected();
        state.SignInAsSpeaker();
        state.LastResponse = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}");
    }

    [When("the organizer requests {string} of a conference that does not exist")]
    public async Task WhenTheOrganizerRequestsOfAConferenceThatDoesNotExist(string resource)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.GetAsync(
            $"/api/conferences/{Guid.CreateVersion7()}{resource}"
        );
    }

    [When("an anonymous visitor requests the program of the conference")]
    public async Task WhenAnAnonymousVisitorRequestsTheProgramOfTheConference()
    {
        await WaitUntilConferenceIsProjected();
        state.SignOut();
        state.LastResponse = await httpClient.GetAsync(
            $"/api/conferences/{state.ConferenceId}/program"
        );
    }

    [When("an anonymous visitor lists the conferences with the status {word}")]
    public async Task WhenAnAnonymousVisitorListsTheConferencesWithTheStatus(string status)
    {
        state.SignOut();
        state.LastResponse = await httpClient.GetAsync($"/api/conferences?status={status}");
    }

    [When("an anonymous visitor lists the conferences that accept submissions")]
    public async Task WhenAnAnonymousVisitorListsTheConferencesThatAcceptSubmissions()
    {
        state.SignOut();
        state.LastResponse = await httpClient.GetAsync(
            "/api/conferences?acceptingSubmissions=true"
        );
    }

    [When("the other organizer requests {string} of the conference")]
    public async Task WhenTheOtherOrganizerRequestsOfTheConference(string resource)
    {
        await WaitUntilConferenceIsProjected();
        state.SignInAsOtherOrganizer();
        state.LastResponse = await httpClient.GetAsync(
            $"/api/conferences/{state.ConferenceId}{resource}"
        );
    }

    [When("the organizer accepts the talk")]
    public async Task WhenTheOrganizerAcceptsTheTalk()
    {
        state.SignInAsOrganizer();
        var response = await httpClient.PutAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/accept",
            content: null
        );
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [When("the organizer rejects the talk")]
    public async Task WhenTheOrganizerRejectsTheTalk()
    {
        state.SignInAsOrganizer();
        var response = await httpClient.PutAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/reject",
            content: null
        );
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [When("the organizer schedules the talk in the room {string}")]
    public async Task WhenTheOrganizerSchedulesTheTalkInTheRoom(string roomName)
    {
        state.SignInAsOrganizer();

        // The first of the two days the test conference takes place on.
        var start = new DateTimeOffset(2099, 5, 18, 9, 0, 0, TimeSpan.Zero);
        var scheduleResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/schedule",
            new { Start = start, End = start.AddMinutes(30) }
        );
        Assert.Equal(HttpStatusCode.NoContent, scheduleResponse.StatusCode);

        var roomResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/room",
            new { RoomId = state.RoomIds[roomName] }
        );
        Assert.Equal(HttpStatusCode.NoContent, roomResponse.StatusCode);
    }

    [Then("the conference list eventually shows exactly {string}")]
    public async Task ThenTheConferenceListEventuallyShowsExactly(string expectedNames)
    {
        var expected = expectedNames.Split(", ").Order().ToList();

        // The list is read from the read model, which the conferences reach asynchronously.
        var names = await Eventually.Succeeds(
            async () =>
            {
                state.SignOut();
                var response = await httpClient.GetAsync(
                    state.LastResponse.RequestMessage!.RequestUri!.PathAndQuery
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var page = await response.Content.ReadFromJsonAsync<
                    PagedResult<GetAllConferencesDto>
                >(ResponseJsonOptions);
                var listed = page!.Items.Select(c => c.Name).Order().ToList();
                return listed.SequenceEqual(expected) ? listed : null;
            },
            $"GET {state.LastResponse.RequestMessage!.RequestUri!.PathAndQuery} listing exactly {expectedNames}"
        );

        Assert.Equal(expected, names);
    }

    [Then(
        "the conference details eventually show the description {string}, the website {string}, the speaker notes {string} and the submission deadline {string}"
    )]
    public async Task ThenTheConferenceDetailsEventuallyShowTheCallDetails(
        string description,
        string website,
        string speakerNotes,
        string submissionDeadline
    ) =>
        await AssertCallDetailsEventuallyShow(
            description,
            website,
            speakerNotes,
            DateTimeOffset.Parse(submissionDeadline)
        );

    [Then(
        "the conference details eventually show no description, website, speaker notes or submission deadline"
    )]
    public async Task ThenTheConferenceDetailsEventuallyShowNoCallDetails() =>
        await AssertCallDetailsEventuallyShow(null, null, null, null);

    [Then(
        "an anonymous visitor eventually sees the conference with the description {string}, the website {string} and the speaker notes {string}"
    )]
    public async Task ThenAnAnonymousVisitorEventuallySeesTheCallDetails(
        string description,
        string website,
        string speakerNotes
    )
    {
        // The conference is a draft until its status change has been projected, and a draft is
        // only visible to its organizer.
        state.SignOut();
        var dto = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                return await response.Content.ReadFromJsonAsync<GetConferenceByIdDto>(
                    ResponseJsonOptions
                );
            },
            $"GET /api/conferences/{state.ConferenceId} visible to an anonymous visitor"
        );
        Assert.Equal(description, dto.Description);
        Assert.Equal(website, dto.Website);
        Assert.Equal(speakerNotes, dto.SpeakerNotes);
    }

    private async Task AssertCallDetailsEventuallyShow(
        string? description,
        string? website,
        string? speakerNotes,
        DateTimeOffset? submissionDeadline
    )
    {
        // Persisted state: the conference read model in MongoDB.
        var readModel = await Eventually.Succeeds(
            async () =>
            {
                var model = await GetConferenceReadModel();
                return
                    model is not null
                    && model.Description == description
                    && model.Website == website
                    && model.SpeakerNotes == speakerNotes
                    && model.SubmissionDeadline == submissionDeadline
                    ? model
                    : null;
            },
            $"Conference {state.ConferenceId} read model showing the call details"
        );
        Assert.Equal(description, readModel.Description);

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
                    && dto.Description == description
                    && dto.Website == website
                    && dto.SpeakerNotes == speakerNotes
                    && dto.SubmissionDeadline == submissionDeadline
                    ? dto
                    : null;
            },
            $"GET /api/conferences/{state.ConferenceId} showing the call details"
        );
        Assert.Equal(website, details.Website);
    }

    [Then("the conference request fails with status {int}")]
    public void ThenTheConferenceRequestFailsWithStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then(
        "the conference details eventually show the conference {string} at {string} with status {word} and {int} talk type(s)"
    )]
    public async Task ThenTheConferenceDetailsEventuallyShowTheConference(
        string name,
        string locationName,
        string status,
        int talkTypesCount
    )
    {
        // Persisted state: the conference read model in MongoDB.
        var readModel = await Eventually.Succeeds(
            async () =>
            {
                var model = await GetConferenceReadModel();
                var matches =
                    model is not null
                    && model.Name == name
                    && model.LocationName == locationName
                    && model.Status == status
                    && model.TalkTypes.Count == talkTypesCount;
                return matches ? model : null;
            },
            $"Conference {state.ConferenceId} read model showing {name} at {locationName} with status {status}"
        );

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
                var matches =
                    dto is not null
                    && dto.Name == name
                    && dto.LocationName == locationName
                    && dto.Status == status
                    && dto.TalkTypesCount == talkTypesCount;
                return matches ? dto : null;
            },
            $"GET /api/conferences/{state.ConferenceId} showing {name} at {locationName} with status {status}"
        );
        Assert.Equal(state.ConferenceId, details.Id);
        Assert.Equal(readModel.OrganizerId.Value.Value, details.OrganizerId);
    }

    [Then("the conference details eventually show {string} without dates, venue and address")]
    public async Task ThenTheConferenceDetailsEventuallyShowOnlyTheName(string name) =>
        await AssertConferenceDetailsEventuallyShow(name, locationName: null);

    [Then("the conference details eventually show {string} at the venue {string} without dates")]
    public async Task ThenTheConferenceDetailsEventuallyShowTheVenue(
        string name,
        string locationName
    ) => await AssertConferenceDetailsEventuallyShow(name, locationName);

    private async Task AssertConferenceDetailsEventuallyShow(string name, string? locationName)
    {
        // Persisted state: the conference read model in MongoDB.
        var readModel = await Eventually.Succeeds(
            async () =>
            {
                var model = await GetConferenceReadModel();
                return
                    model is not null
                    && model.Name == name
                    && model.Start is null
                    && model.End is null
                    ? model
                    : null;
            },
            $"Conference {state.ConferenceId} read model named {name}"
        );
        Assert.Null(readModel.Start);
        Assert.Null(readModel.End);
        Assert.Equal(locationName, readModel.LocationName);
        Assert.Null(readModel.Street);
        Assert.Null(readModel.City);
        Assert.Null(readModel.State);
        Assert.Null(readModel.PostalCode);
        Assert.Null(readModel.Country);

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
                    && dto.StartDate is null
                    && dto.EndDate is null
                    ? dto
                    : null;
            },
            $"GET /api/conferences/{state.ConferenceId} showing {name}"
        );
        Assert.Null(details.StartDate);
        Assert.Null(details.EndDate);
        Assert.Equal(locationName, details.LocationName);
        Assert.Null(details.Street);
        Assert.Null(details.City);
        Assert.Null(details.State);
        Assert.Null(details.PostalCode);
        Assert.Null(details.Country);
    }

    [Then(
        "the conference details eventually show {int} talk(s) of which {int} are accepted and {int} are unscheduled"
    )]
    public async Task ThenTheConferenceDetailsEventuallyShow(
        int talks,
        int accepted,
        int unscheduled
    )
    {
        // Persisted state: the talk read models of the conference in MongoDB.
        await Eventually.Succeeds(
            async () =>
            {
                var talkReadModels = await GetTalkReadModels();
                var acceptedTalks = talkReadModels
                    .Where(t => t.Status == nameof(TalkStatus.Accepted))
                    .ToList();
                var matches =
                    talkReadModels.Count == talks
                    && acceptedTalks.Count == accepted
                    && acceptedTalks.Count(t => t.SlotStart is null || t.RoomId is null)
                        == unscheduled;
                return matches ? talkReadModels : null;
            },
            $"Conference {state.ConferenceId} having {talks} talk(s), {accepted} accepted, {unscheduled} unscheduled in the database"
        );

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var details = await response.Content.ReadFromJsonAsync<GetConferenceByIdDto>(
                    ResponseJsonOptions
                );
                var matches =
                    details is not null
                    && details.TalksCount == talks
                    && details.AcceptedTalksCount == accepted
                    && details.UnscheduledAcceptedTalksCount == unscheduled;
                return matches ? details : null;
            },
            $"GET /api/conferences/{state.ConferenceId} showing {talks} talk(s), {accepted} accepted, {unscheduled} unscheduled"
        );
    }

    [Then("the conference offers the talk type {string} of {int} minutes")]
    public async Task ThenTheConferenceOffersTheTalkType(string name, int durationInMinutes)
    {
        // Persisted state: the conference read model in MongoDB.
        await Eventually.Succeeds(
            async () =>
            {
                var readModel = await GetConferenceReadModel();
                return
                    readModel?.TalkTypes.Any(tt =>
                        tt.Name == name && tt.DurationInMinutes == durationInMinutes
                    ) == true
                    ? readModel
                    : null;
            },
            $"Conference {state.ConferenceId} read model offering the talk type {name}"
        );

        // Read path: routing, controller and DTO mapping.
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
                return
                    talkTypes?.Any(tt =>
                        tt.Name == name && tt.DurationInMinutes == durationInMinutes
                    ) == true
                    ? talkTypes
                    : null;
            },
            $"GET /api/conferences/{state.ConferenceId}/talk-types listing {name}"
        );
    }

    [Then("the conference program eventually shows the talk {string} in the room {string}")]
    public async Task ThenTheConferenceProgramEventuallyShowsTheTalk(string title, string roomName)
    {
        // Persisted state: the talk read model in MongoDB.
        await Eventually.Succeeds(
            async () =>
                (await GetTalkReadModels()).FirstOrDefault(t =>
                    t.Title == title
                    && t.RoomName == roomName
                    && t.SlotStart is not null
                    && t.SlotEnd is not null
                ),
            $"Talk {title} scheduled in room {roomName} in the database"
        );

        // Read path: routing, controller and DTO mapping (the program is public).
        state.SignOut();
        var entry = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/program"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var program = await response.Content.ReadFromJsonAsync<
                    List<GetConferenceProgramDto>
                >(ResponseJsonOptions);
                return program?.FirstOrDefault(p => p.TalkTitle == title && p.RoomName == roomName);
            },
            $"GET /api/conferences/{state.ConferenceId}/program showing {title}"
        );
        Assert.Equal(state.TalkId, entry.TalkId);
        Assert.NotNull(entry.SlotStart);
        Assert.NotNull(entry.SlotEnd);
    }

    [Then("the conference schedule shows the talk {string} as {word} in the room {string}")]
    public async Task ThenTheConferenceScheduleShowsTheTalk(
        string title,
        string status,
        string roomName
    )
    {
        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/schedule");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var schedule = await response.Content.ReadFromJsonAsync<List<GetConferenceScheduleDto>>(
            ResponseJsonOptions
        );
        Assert.NotNull(schedule);
        var entry = Assert.Single(schedule, s => s.Title == title);
        Assert.Equal(status, entry.Status);
        Assert.Equal(roomName, entry.RoomName);
        Assert.Equal(state.RoomIds[roomName], entry.RoomId);
        Assert.NotNull(entry.SlotStart);
        Assert.NotNull(entry.SlotEnd);
    }

    [Then("the conference talks list the talk {string} by {string}")]
    public async Task ThenTheConferenceTalksListTheTalk(string title, string speakerName)
    {
        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/talks");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await response.Content.ReadFromJsonAsync<PagedResult<GetConferenceTalksDto>>(
            ResponseJsonOptions
        );
        Assert.NotNull(page);
        var talk = Assert.Single(page.Items, t => t.Title == title);
        Assert.Equal(speakerName, talk.SpeakerName);
        Assert.Equal(state.TalkId, talk.Id);
    }

    [Then(
        "the conference talks show the talk {string} of type {string} with abstract {string} by the speaker with biography {string}"
    )]
    public async Task ThenTheConferenceTalksShowTheTalk(
        string title,
        string talkTypeName,
        string @abstract,
        string speakerBiography
    )
    {
        var talk = await GetConferenceTalk(title);

        Assert.Equal(@abstract, talk.Abstract);
        Assert.Equal(talkTypeName, talk.TalkTypeName);
        Assert.Equal(state.TalkTypeId, talk.TalkTypeId);
        Assert.Equal(speakerBiography, talk.SpeakerBiography);
    }

    [Then("the conference talks show the co-speaker {string} with biography {string}")]
    public async Task ThenTheConferenceTalksShowTheCoSpeaker(string name, string biography)
    {
        var talk = await GetConferenceTalk(null);

        var coSpeaker = Assert.Single(talk.CoSpeakers);
        Assert.Equal(state.OtherSpeakerId, coSpeaker.SpeakerId);
        Assert.Equal(name, coSpeaker.SpeakerName);
        Assert.Equal(biography, coSpeaker.Biography);
    }

    private async Task<GetConferenceTalksDto> GetConferenceTalk(string? title)
    {
        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/talks");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await response.Content.ReadFromJsonAsync<PagedResult<GetConferenceTalksDto>>(
            ResponseJsonOptions
        );
        Assert.NotNull(page);
        return Assert.Single(page.Items, t => title is null || t.Title == title);
    }

    /// <summary>
    /// A conference that was only just created has not necessarily reached the read model yet;
    /// asking for it earlier would answer 404 for a conference that does exist.
    /// </summary>
    private Task<ConferenceDetailsReadModel> WaitUntilConferenceIsProjected() =>
        Eventually.Succeeds(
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

    private async Task<IReadOnlyList<ConferenceTalkReadModel>> GetTalkReadModels()
    {
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var repository =
            scope.ServiceProvider.GetRequiredService<IConferenceTalkReadModelRepository>();
        return await repository.GetByConferenceId(new ConferenceId(new GuidV7(state.ConferenceId)));
    }
}
