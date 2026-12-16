using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.AssignTalkToRoom;
using ConferenceExample.Conference.Application.GetConferenceSchedule;
using ConferenceExample.Conference.Application.ScheduleTalk;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Placing accepted talks in the schedule: when and where, and what the conference refuses. The
/// schedule is read back through the organizer's schedule endpoint, polling because it is
/// projected asynchronously.
/// </summary>
[Binding]
public class ConferenceSchedulingSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the organizer schedules the talk from {string} to {string} in the room {string}")]
    public async Task WhenTheOrganizerSchedulesTheTalkInTheRoom(
        string start,
        string end,
        string roomName
    )
    {
        await WhenTheOrganizerTriesToScheduleTheTalkInTheRoom(start, end, roomName);
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [When("the organizer moves the talk to {string} - {string} in the room {string}")]
    public async Task WhenTheOrganizerMovesTheTalk(string start, string end, string roomName)
    {
        await WhenTheOrganizerTriesToScheduleTheTalkInTheRoom(start, end, roomName);
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [When(
        "the organizer tries to schedule the talk from {string} to {string} in the room {string}"
    )]
    public async Task WhenTheOrganizerTriesToScheduleTheTalkInTheRoom(
        string start,
        string end,
        string roomName
    )
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/schedule",
            new ScheduleTalkDto
            {
                Start = DateTimeOffset.Parse(start),
                End = DateTimeOffset.Parse(end),
                RoomId = state.RoomIds[roomName],
            }
        );
    }

    [When("the organizer tries to schedule the talk from {string} to {string}")]
    public async Task WhenTheOrganizerTriesToScheduleTheTalk(string start, string end)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/schedule",
            new ScheduleTalkDto
            {
                Start = DateTimeOffset.Parse(start),
                End = DateTimeOffset.Parse(end),
            }
        );
    }

    [When("the organizer tries to assign the talk to the room {string}")]
    public async Task WhenTheOrganizerTriesToAssignTheTalkToTheRoom(string roomName)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/room",
            new AssignTalkToRoomDto { RoomId = state.RoomIds[roomName] }
        );
    }

    [Then("the talk {string} is in the schedule from {string} to {string} in the room {string}")]
    public async Task ThenTheTalkIsInTheScheduleInTheRoom(
        string title,
        string start,
        string end,
        string roomName
    )
    {
        var expectedStart = DateTimeOffset.Parse(start);
        var expectedEnd = DateTimeOffset.Parse(end);

        var entry = await Eventually.Succeeds(
            async () =>
                (await GetSchedule()).FirstOrDefault(s =>
                    s.Title == title
                    && s.SlotStart == expectedStart
                    && s.SlotEnd == expectedEnd
                    && s.RoomName == roomName
                ),
            $"GET /api/conferences/{state.ConferenceId}/schedule listing {title} from {start} to {end} in {roomName}"
        );
        Assert.Equal(state.RoomIds[roomName], entry.RoomId);
    }

    [Then("the talk {string} is not in the schedule yet")]
    public async Task ThenTheTalkIsNotInTheScheduleYet(string title)
    {
        // The talk was accepted before, so it shows up as soon as the projection has caught up.
        var entry = await Eventually.Succeeds(
            async () =>
                (await GetSchedule()).FirstOrDefault(s =>
                    s.Title == title && s.Status == "Accepted"
                ),
            $"GET /api/conferences/{state.ConferenceId}/schedule listing {title} as Accepted"
        );

        Assert.Null(entry.SlotStart);
        Assert.Null(entry.SlotEnd);
        Assert.Null(entry.RoomId);
        Assert.Null(entry.RoomName);
    }

    private async Task<List<GetConferenceScheduleDto>> GetSchedule()
    {
        state.SignInAsOrganizer();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/schedule");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var schedule = await response.Content.ReadFromJsonAsync<List<GetConferenceScheduleDto>>(
            ResponseJsonOptions
        );
        return Assert.IsType<List<GetConferenceScheduleDto>>(schedule);
    }
}
