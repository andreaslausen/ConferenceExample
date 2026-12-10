using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.AddRoom;
using ConferenceExample.Conference.Application.GetConferenceRooms;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Adding and removing rooms of a conference. The room list is read back both from the event
/// store (by loading the aggregate through its repository) and through the API.
/// </summary>
[Binding]
public class ConferenceRoomSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly Dictionary<string, Guid> _roomIdsByName = [];

    [Given("the organizer has added the room {string} to the conference")]
    public async Task GivenTheOrganizerHasAddedTheRoomToTheConference(string name)
    {
        await WhenTheOrganizerAddsTheRoomToTheConference(name);
        Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);
    }

    [When("the organizer adds the room {string} to the conference")]
    public async Task WhenTheOrganizerAddsTheRoomToTheConference(string name)
    {
        state.SignInAsOrganizer();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/rooms",
            new AddRoomDto { Name = name }
        );

        if (state.LastResponse.StatusCode == HttpStatusCode.Created)
        {
            var room = await state.LastResponse.Content.ReadFromJsonAsync<RoomAddedDto>(
                ResponseJsonOptions
            );
            Assert.NotNull(room);
            _roomIdsByName[name] = room.RoomId;
        }
    }

    [When("the organizer removes the room {string} from the conference")]
    public async Task WhenTheOrganizerRemovesTheRoomFromTheConference(string name)
    {
        state.SignInAsOrganizer();

        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/conferences/{state.ConferenceId}/rooms/{_roomIdsByName[name]}"
        );
    }

    [Then("the room is added with status {int}")]
    public void ThenTheRoomIsAddedWithStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then("the room is removed with status {int}")]
    public void ThenTheRoomIsRemovedWithStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then("the conference has the rooms {string}")]
    public async Task ThenTheConferenceHasTheRooms(string expectedNames) =>
        await AssertConferenceRooms(
            expectedNames.Split(',', StringSplitOptions.TrimEntries).Order().ToList()
        );

    [Then("the conference has no rooms")]
    public async Task ThenTheConferenceHasNoRooms() => await AssertConferenceRooms([]);

    private async Task AssertConferenceRooms(List<string> expectedNames)
    {
        // Persisted state: the aggregate is rebuilt from the stored events.
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConferenceRepository>();
        var result = await repository.GetById(new ConferenceId(new GuidV7(state.ConferenceId)));
        Assert.True(result.IsSuccess);
        var conference = result.Value;
        Assert.Equal(expectedNames, conference.Rooms.Select(r => r.Name.Value).Order().ToList());

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/rooms");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var rooms = await response.Content.ReadFromJsonAsync<List<GetConferenceRoomsDto>>(
            ResponseJsonOptions
        );
        Assert.NotNull(rooms);
        Assert.Equal(expectedNames, rooms.Select(r => r.Name).Order().ToList());
    }
}
