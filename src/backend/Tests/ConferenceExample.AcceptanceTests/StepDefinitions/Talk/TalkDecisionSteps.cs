using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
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
/// The same goes for the organizer's reason for a rejection, which the Conference BC projects too.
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

    [When("the organizer rejects the talk with the reason {string}")]
    public async Task WhenTheOrganizerRejectsTheTalkWithTheReason(string reason)
    {
        var response = await RejectAsOrganizer(reason);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [When("the organizer rejects the talk with a reason of {int} characters")]
    public async Task WhenTheOrganizerRejectsTheTalkWithALongReason(int length)
    {
        var response = await RejectAsOrganizer(new string('x', length));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [When("the organizer tries to reject the talk with a reason of {int} characters")]
    public async Task WhenTheOrganizerTriesToRejectTheTalkWithALongReason(int length) =>
        state.LastResponse = await RejectAsOrganizer(new string('x', length));

    [When("the other organizer tries to reject the talk with the reason {string}")]
    public async Task WhenTheOtherOrganizerTriesToRejectTheTalkWithTheReason(string reason)
    {
        state.SignInAsOtherOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/reject",
            new { Reason = reason }
        );
    }

    [Then("the submission eventually has the status Rejected with the reason {string}")]
    public async Task ThenTheSubmissionHasTheRejectionReason(string reason)
    {
        var document = await WaitForSubmissionDocument(d =>
            d.Status == "Rejected" && d.DecisionReason == reason
        );
        Assert.Equal(reason, document.DecisionReason);

        var submission = await WaitForSubmissionResponse(s =>
            s.Status == "Rejected" && s.DecisionReason == reason
        );
        Assert.Equal(reason, submission.DecisionReason);
    }

    [Then("the submission eventually has the status Rejected with a reason of {int} characters")]
    public async Task ThenTheSubmissionHasALongRejectionReason(int length)
    {
        var reason = new string('x', length);
        var document = await WaitForSubmissionDocument(d =>
            d.Status == "Rejected" && d.DecisionReason == reason
        );
        Assert.Equal(length, document.DecisionReason?.Length);
    }

    [Then("the submission eventually has the status {word} without a reason")]
    public async Task ThenTheSubmissionHasTheStatusWithoutAReason(string status)
    {
        var document = await WaitForSubmissionDocument(d =>
            d.Status == status && d.DecisionReason is null
        );
        Assert.Null(document.DecisionReason);

        var submission = await WaitForSubmissionResponse(s =>
            s.Status == status && s.DecisionReason is null
        );
        Assert.Null(submission.DecisionReason);
    }

    [Then(
        "the conference talks eventually show the talk {string} as Rejected with the reason {string}"
    )]
    public async Task ThenTheConferenceTalksShowTheRejectionReason(string title, string reason)
    {
        var readModel = await WaitForConferenceTalkReadModel(t =>
            t.Status == nameof(TalkStatus.Rejected) && t.DecisionReason == reason
        );
        Assert.Equal(reason, readModel.DecisionReason);

        var talk = await WaitForConferenceTalkResponse(title, t =>
            t.Status == nameof(TalkStatus.Rejected) && t.DecisionReason == reason
        );
        Assert.Equal(reason, talk.DecisionReason);
    }

    [Then("the conference talks eventually show the talk {string} as {word} without a reason")]
    public async Task ThenTheConferenceTalksShowTheTalkWithoutAReason(string title, string status)
    {
        var readModel = await WaitForConferenceTalkReadModel(t =>
            t.Status == status && t.DecisionReason is null
        );
        Assert.Null(readModel.DecisionReason);

        var talk = await WaitForConferenceTalkResponse(title, t =>
            t.Status == status && t.DecisionReason is null
        );
        Assert.Null(talk.DecisionReason);
    }

    [Then(
        "the list of the other speaker's talks eventually shows the talk {string} as {word} at {string}"
    )]
    public async Task ThenTheListShowsTheDecisionToTheOtherSpeaker(
        string title,
        string expectedStatus,
        string conferenceName
    )
    {
        state.SignInAsOtherSpeaker();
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
            $"GET /api/talks/my-talks of the other speaker showing {title} as {expectedStatus} at {conferenceName}"
        );

        Assert.False(talk.IsOwner);
        var submission = Assert.Single(talk.Submissions);
        Assert.Equal(state.ConferenceId, submission.ConferenceId);
    }

    [Then("the list of the other speaker's talks does not show the talk {string}")]
    public async Task ThenTheListDoesNotShowTheTalkToTheOtherSpeaker(string title)
    {
        state.SignInAsOtherSpeaker();
        var talks = await GetMyTalks();

        Assert.DoesNotContain(talks!, t => t.Title == title);
    }

    [When("the other speaker tries to read the submissions of the talk")]
    public async Task WhenTheOtherSpeakerTriesToReadTheSubmissions()
    {
        state.SignInAsOtherSpeaker();
        state.LastResponse = await httpClient.GetAsync($"/api/talks/{state.TalkId}/submissions");
    }

    [Then(
        "the other speaker eventually sees the submission with the time slot and the room {string}"
    )]
    public async Task ThenTheOtherSpeakerSeesTheTimeSlotAndTheRoom(string roomName)
    {
        var submission = await WaitForSubmissionResponseOfOtherSpeaker(s =>
            s.SlotStart is not null && s.RoomName == roomName
        );
        Assert.Equal("Accepted", submission.Status);
        Assert.Equal(TimeSpan.FromMinutes(30), submission.SlotEnd - submission.SlotStart);
    }

    [Then("the other speaker eventually sees the submission as Rejected with the reason {string}")]
    public async Task ThenTheOtherSpeakerSeesTheRejectionReason(string reason)
    {
        var submission = await WaitForSubmissionResponseOfOtherSpeaker(s =>
            s.Status == "Rejected" && s.DecisionReason == reason
        );
        Assert.Equal(reason, submission.DecisionReason);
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

    private async Task<HttpResponseMessage> RejectAsOrganizer(string reason)
    {
        state.SignInAsOrganizer();
        return await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/reject",
            new { Reason = reason }
        );
    }

    private Task<ConferenceTalkReadModel> WaitForConferenceTalkReadModel(
        Func<ConferenceTalkReadModel, bool> matches
    ) =>
        Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<IConferenceTalkReadModelRepository>();
                var talks = await repository.GetByConferenceId(
                    new ConferenceId(new GuidV7(state.ConferenceId))
                );
                return talks.FirstOrDefault(t => t.Id == state.TalkId && matches(t));
            },
            $"Talk {state.TalkId} in the conference's talk read model in the database"
        );

    private Task<GetConferenceTalksDto> WaitForConferenceTalkResponse(
        string title,
        Func<GetConferenceTalksDto, bool> matches
    )
    {
        state.SignInAsOrganizer();

        return Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/talks"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var page = await response.Content.ReadFromJsonAsync<
                    PagedResult<GetConferenceTalksDto>
                >(ResponseJsonOptions);

                return page?.Items.FirstOrDefault(t => t.Title == title && matches(t));
            },
            $"GET /api/conferences/{state.ConferenceId}/talks returning the expected talk"
        );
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

    private Task<GetTalkSubmissionsDto> WaitForSubmissionResponseOfOtherSpeaker(
        Func<GetTalkSubmissionsDto, bool> matches
    )
    {
        state.SignInAsOtherSpeaker();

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
            $"GET /api/talks/{state.TalkId}/submissions of the other speaker returning the expected submission"
        );
    }
}
