using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkSubmissions;
using ConferenceExample.Talk.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// What the speaker learns from the conference's decision and schedule: in the list of their
/// talks and in the talk's submissions. Both are read models fed by the Conference BC's events,
/// so every assertion polls, and checks the document in the database as well as the API response.
/// </summary>
[Binding]
public class TalkDecisionSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Then(
        "the list of the speaker's talks eventually shows the talk {string} as {word} at {string}"
    )]
    public async Task ThenTheListShowsTheDecision(
        string title,
        string expectedStatus,
        string conferenceName
    )
    {
        var document = await WaitForSubmissionDocument(d => d.Status == expectedStatus);
        Assert.Equal(expectedStatus, document.Status);

        state.SignInAsSpeaker();
        var talk = await Eventually.Succeeds(
            async () =>
            {
                var talks = await GetMyTalks();
                var candidate = talks?.FirstOrDefault(t => t.Title == title);
                return
                    candidate?.Submissions.Any(s =>
                        s.ConferenceName == conferenceName && s.Status == expectedStatus
                    ) == true
                    ? candidate
                    : null;
            },
            $"GET /api/talks/my-talks showing {title} as {expectedStatus} at {conferenceName}"
        );

        var submission = Assert.Single(talk.Submissions);
        Assert.Equal(state.ConferenceId, submission.ConferenceId);
    }

    [Then("the list of the other speaker's talks shows the talk {string} without submissions")]
    public async Task ThenTheListShowsNoSubmissionsToTheCoSpeaker(string title)
    {
        state.SignInAsOtherSpeaker();
        var talks = await GetMyTalks();

        var talk = Assert.Single(talks!, t => t.Title == title);
        Assert.False(talk.IsOwner);
        Assert.Empty(talk.Submissions);
    }

    [Then("the submission has no time and room yet")]
    public async Task ThenTheSubmissionHasNoTimeAndRoomYet()
    {
        var document = await WaitForSubmissionDocument(_ => true);
        Assert.Null(document.SlotStart);
        Assert.Null(document.SlotEnd);
        Assert.Null(document.RoomName);

        var submission = await WaitForSubmissionResponse(_ => true);
        Assert.Null(submission.SlotStart);
        Assert.Null(submission.SlotEnd);
        Assert.Null(submission.RoomName);
    }

    [Then("the submission eventually shows the time slot and the room {string}")]
    public async Task ThenTheSubmissionShowsTheTimeSlotAndTheRoom(string roomName)
    {
        var document = await WaitForSubmissionDocument(d =>
            d.SlotStart is not null && d.RoomName == roomName
        );
        Assert.Equal(TimeSpan.FromMinutes(30), document.SlotEnd - document.SlotStart);

        var submission = await WaitForSubmissionResponse(s =>
            s.SlotStart is not null && s.RoomName == roomName
        );
        Assert.Equal(document.SlotStart, submission.SlotStart);
        Assert.Equal(document.SlotEnd, submission.SlotEnd);
    }

    [Then("the submission eventually has no time and room any more")]
    public async Task ThenTheSubmissionEventuallyHasNoTimeAndRoomAnyMore()
    {
        var document = await WaitForSubmissionDocument(d =>
            d.SlotStart is null && d.SlotEnd is null && d.RoomName is null
        );
        Assert.NotNull(document);

        var submission = await WaitForSubmissionResponse(s =>
            s.SlotStart is null && s.SlotEnd is null && s.RoomName is null
        );
        Assert.NotNull(submission);
    }

    private async Task<List<GetMyTalksDto>?> GetMyTalks()
    {
        var response = await httpClient.GetAsync("/api/talks/my-talks?page=1&pageSize=50");
        if (response.StatusCode != HttpStatusCode.OK)
            return null;

        var page = await response.Content.ReadFromJsonAsync<PagedResult<GetMyTalksDto>>(
            ResponseJsonOptions
        );
        return page?.Items.ToList();
    }

    private Task<TalkSubmissionDocument> WaitForSubmissionDocument(
        Func<TalkSubmissionDocument, bool> matches
    ) =>
        Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkSubmissionDocumentRepository>();
                var document = await repository.Get(state.TalkId, state.ConferenceId);
                return document is not null && matches(document) ? document : null;
            },
            $"Submission of talk {state.TalkId} to conference {state.ConferenceId} in the database"
        );

    private Task<GetTalkSubmissionsDto> WaitForSubmissionResponse(
        Func<GetTalkSubmissionsDto, bool> matches
    )
    {
        state.SignInAsSpeaker();

        return Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/talks/{state.TalkId}/submissions");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var submissions = await response.Content.ReadFromJsonAsync<
                    List<GetTalkSubmissionsDto>
                >(ResponseJsonOptions);

                return submissions?.FirstOrDefault(s =>
                    s.ConferenceId == state.ConferenceId && matches(s)
                );
            },
            $"GET /api/talks/{state.TalkId}/submissions returning the expected submission"
        );
    }
}
