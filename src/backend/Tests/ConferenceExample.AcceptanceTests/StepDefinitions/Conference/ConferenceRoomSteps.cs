using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.AddRoom;
using ConferenceExample.Conference.Application.GetConferenceRooms;
using ConferenceExample.Conference.Application.UpdateRoom;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Adding and removing rooms of a conference. The room list is projected asynchronously, so it is
/// read back both from the read model in the database and through the API, polling for both.
/// </summary>
[Binding]
public class ConferenceRoomSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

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
            state.RoomIds[name] = room.RoomId;
        }
    }

    [When("the organizer adds the room {string} with a capacity of {int} to the conference")]
    public async Task WhenTheOrganizerAddsTheRoomWithACapacityToTheConference(
        string name,
        int capacity
    )
    {
        state.SignInAsOrganizer();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/rooms",
            new AddRoomDto { Name = name, Capacity = capacity }
        );

        if (state.LastResponse.StatusCode == HttpStatusCode.Created)
        {
            var room = await state.LastResponse.Content.ReadFromJsonAsync<RoomAddedDto>(
                ResponseJsonOptions
            );
            Assert.NotNull(room);
            state.RoomIds[name] = room.RoomId;
        }
    }

    [Given("the organizer has added the room {string} with a capacity of {int} to the conference")]
    public async Task GivenTheOrganizerHasAddedTheRoomWithACapacityToTheConference(
        string name,
        int capacity
    )
    {
        await WhenTheOrganizerAddsTheRoomWithACapacityToTheConference(name, capacity);
        Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);
    }

    [When("the organizer changes the room {string} to the name {string} and a capacity of {int}")]
    public async Task WhenTheOrganizerChangesTheRoom(string name, string newName, int capacity) =>
        await ChangeRoom(state.RoomIds[name], name, newName, capacity);

    [When("the organizer changes the room {string} to the name {string} without a capacity")]
    public async Task WhenTheOrganizerChangesTheRoomWithoutACapacity(string name, string newName) =>
        await ChangeRoom(state.RoomIds[name], name, newName, null);

    [When("the organizer changes an unknown room to the name {string}")]
    public async Task WhenTheOrganizerChangesAnUnknownRoom(string newName) =>
        await ChangeRoom(Guid.CreateVersion7(), null, newName, null);

    [When("the other organizer tries to change the room {string} to the name {string}")]
    public async Task WhenTheOtherOrganizerTriesToChangeTheRoom(string name, string newName)
    {
        state.SignInAsOtherOrganizer();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/rooms/{state.RoomIds[name]}",
            new UpdateRoomDto { Name = newName }
        );
    }

    [When("the other organizer tries to add the room {string} to the conference")]
    public async Task WhenTheOtherOrganizerTriesToAddTheRoomToTheConference(string name)
    {
        state.SignInAsOtherOrganizer();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/rooms",
            new AddRoomDto { Name = name }
        );
    }

    [When("the organizer removes the room {string} from the conference")]
    public async Task WhenTheOrganizerRemovesTheRoomFromTheConference(string name)
    {
        state.SignInAsOrganizer();

        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/conferences/{state.ConferenceId}/rooms/{state.RoomIds[name]}"
        );
    }

    private async Task ChangeRoom(Guid roomId, string? name, string newName, int? capacity)
    {
        state.SignInAsOrganizer();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/rooms/{roomId}",
            new UpdateRoomDto { Name = newName, Capacity = capacity }
        );

        if (name is not null && state.LastResponse.StatusCode == HttpStatusCode.NoContent)
        {
            state.RoomIds.Remove(name);
            state.RoomIds[newName] = roomId;
        }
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

    [Then("the conference has the room {string} with a capacity of {int}")]
    public async Task ThenTheConferenceHasTheRoomWithACapacity(string name, int capacity) =>
        await AssertConferenceRoom(name, capacity);

    [Then("the conference has the room {string} without a capacity")]
    public async Task ThenTheConferenceHasTheRoomWithoutACapacity(string name) =>
        await AssertConferenceRoom(name, null);

    private async Task AssertConferenceRoom(string name, int? capacity)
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

                return result.Value.Rooms.FirstOrDefault(r =>
                    r.Id == state.RoomIds[name] && r.Name == name && r.Capacity == capacity
                );
            },
            $"Conference {state.ConferenceId} read model having the room {name} with the capacity {capacity}"
        );

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/rooms"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var rooms = await response.Content.ReadFromJsonAsync<List<GetConferenceRoomsDto>>(
                    ResponseJsonOptions
                );
                return rooms?.FirstOrDefault(r =>
                    r.Id == state.RoomIds[name] && r.Name == name && r.Capacity == capacity
                );
            },
            $"GET /api/conferences/{state.ConferenceId}/rooms listing the room {name} with the capacity {capacity}"
        );
    }

    private async Task AssertConferenceRooms(List<string> expectedNames)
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

                var names = result.Value.Rooms.Select(r => r.Name).Order().ToList();
                return names.SequenceEqual(expectedNames) ? names : null;
            },
            $"Conference {state.ConferenceId} read model having the rooms [{string.Join(", ", expectedNames)}]"
        );

        // Read path: routing, controller and DTO mapping.
        state.SignInAsOrganizer();
        await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/rooms"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var rooms = await response.Content.ReadFromJsonAsync<List<GetConferenceRoomsDto>>(
                    ResponseJsonOptions
                );
                var names = rooms?.Select(r => r.Name).Order().ToList();
                return names is not null && names.SequenceEqual(expectedNames) ? names : null;
            },
            $"GET /api/conferences/{state.ConferenceId}/rooms returning [{string.Join(", ", expectedNames)}]"
        );
    }
}
