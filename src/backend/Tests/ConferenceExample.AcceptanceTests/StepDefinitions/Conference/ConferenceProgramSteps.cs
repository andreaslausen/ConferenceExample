using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.AssignTalkToRoom;
using ConferenceExample.Conference.Application.GetConferenceProgram;
using ConferenceExample.Conference.Application.GetConferenceRooms;
using ConferenceExample.Conference.Application.ScheduleTalk;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Accepting and scheduling a submitted talk, and the public program that results from it. The
/// program is read anonymously, as a visitor would.
/// </summary>
[Binding]
public class ConferenceProgramSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the organizer accepts the talk and schedules it in the room {string}")]
    public async Task WhenTheOrganizerAcceptsAndSchedulesTheTalk(string roomName)
    {
        state.SignInAsOrganizer();
        var conference = $"/api/conferences/{state.ConferenceId}";

        var rooms = await httpClient.GetFromJsonAsync<List<GetConferenceRoomsDto>>(
            $"{conference}/rooms",
            ResponseJsonOptions
        );
        var room = Assert.Single(rooms!, r => r.Name == roomName);

        var accepted = await httpClient.PutAsync($"{conference}/talks/{state.TalkId}/accept", null);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);

        var start = DateTimeOffset.UtcNow.AddMonths(1).AddHours(1);
        var scheduled = await httpClient.PutAsJsonAsync(
            $"{conference}/talks/{state.TalkId}/schedule",
            new ScheduleTalkDto { Start = start, End = start.AddMinutes(30) }
        );
        Assert.Equal(HttpStatusCode.NoContent, scheduled.StatusCode);

        var assigned = await httpClient.PutAsJsonAsync(
            $"{conference}/talks/{state.TalkId}/room",
            new AssignTalkToRoomDto { RoomId = room.Id }
        );
        Assert.Equal(HttpStatusCode.NoContent, assigned.StatusCode);
    }

    [Then("the public program lists the talk {string} by {string} with the co-speakers {string}")]
    public async Task ThenTheProgramListsTheTalkWithCoSpeakers(
        string title,
        string speaker,
        string coSpeakers
    )
    {
        var entry = await WaitForProgramEntry(title);

        Assert.Equal(speaker, entry.SpeakerName);
        Assert.Equal(coSpeakers.Split(", "), entry.CoSpeakerNames);
    }

    [Then("the public program lists the talk {string} by {string} without co-speakers")]
    public async Task ThenTheProgramListsTheTalkWithoutCoSpeakers(string title, string speaker)
    {
        var entry = await WaitForProgramEntry(title);

        Assert.Equal(speaker, entry.SpeakerName);
        Assert.Empty(entry.CoSpeakerNames);
    }

    private async Task<GetConferenceProgramDto> WaitForProgramEntry(string title)
    {
        state.SignOut();

        return await Eventually.Succeeds(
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
                return program?.FirstOrDefault(e => e.TalkTitle == title && e.RoomName is not null);
            },
            $"GET /api/conferences/{state.ConferenceId}/program listing {title}"
        );
    }
}
