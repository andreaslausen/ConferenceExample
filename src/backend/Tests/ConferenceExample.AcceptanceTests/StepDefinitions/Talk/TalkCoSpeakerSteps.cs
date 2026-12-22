using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Talk.Application.EditTalk;
using ConferenceExample.Talk.Application.GetCoSpeakerInvitations;
using ConferenceExample.Talk.Application.GetMyTalks;
using ConferenceExample.Talk.Application.GetTalkById;
using ConferenceExample.Talk.Application.GetTalkNotifications;
using ConferenceExample.Talk.Application.InviteCoSpeaker;
using ConferenceExample.Talk.Application.SubmitTalkToConference;
using ConferenceExample.Talk.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;
using ConferenceTalkDocument = ConferenceExample.Conference.Persistence.Projections.ConferenceTalkDocument;
using ConferenceTalkRepository = ConferenceExample.Conference.Persistence.Projections.IConferenceTalkDocumentRepository;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// Co-speakers: the owner invites them, they become co-speakers by accepting, they see the talk
/// read-only, and a submission carries a snapshot of everyone involved to the conference.
/// </summary>
[Binding]
public class TalkCoSpeakerSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Given("the speaker has invited the other speaker as co-speaker")]
    public async Task GivenTheSpeakerHasInvitedTheOtherSpeaker()
    {
        await InviteKnownCoSpeaker(state.OtherSpeakerId);
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [Given("the speaker has invited further speaker {int} as co-speaker")]
    public async Task GivenTheSpeakerHasInvitedFurtherSpeaker(int number)
    {
        await InviteKnownCoSpeaker(state.FurtherSpeakers[number - 1].SpeakerId);
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [Given("the other speaker has accepted the invitation")]
    public async Task GivenTheOtherSpeakerHasAcceptedTheInvitation()
    {
        state.SignInAsOtherSpeaker();
        await AnswerInvitation("accept");
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [Given("further speaker {int} has accepted the invitation")]
    public async Task GivenFurtherSpeakerHasAcceptedTheInvitation(int number)
    {
        state.SignInAsFurtherSpeaker(number);
        await AnswerInvitation("accept");
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [Given("the other speaker has declined the invitation")]
    public async Task GivenTheOtherSpeakerHasDeclinedTheInvitation()
    {
        state.SignInAsOtherSpeaker();
        await AnswerInvitation("decline");
        Assert.Equal(HttpStatusCode.NoContent, state.LastResponse.StatusCode);
    }

    [When("the speaker invites the other speaker as co-speaker")]
    public async Task WhenTheSpeakerInvitesTheOtherSpeaker()
    {
        await InviteKnownCoSpeaker(state.OtherSpeakerId);
    }

    [When("the speaker invites further speaker {int} as co-speaker")]
    public async Task WhenTheSpeakerInvitesFurtherSpeaker(int number)
    {
        await InviteKnownCoSpeaker(state.FurtherSpeakers[number - 1].SpeakerId);
    }

    [When("the speaker invites themselves as co-speaker")]
    public async Task WhenTheSpeakerInvitesThemselves()
    {
        await InviteCoSpeaker(state.SpeakerId);
    }

    [When("the speaker invites a speaker without a profile as co-speaker")]
    public async Task WhenTheSpeakerInvitesASpeakerWithoutAProfile()
    {
        await InviteCoSpeaker(Guid.CreateVersion7());
    }

    [When("the other speaker accepts the invitation")]
    public async Task WhenTheOtherSpeakerAcceptsTheInvitation()
    {
        state.SignInAsOtherSpeaker();
        await AnswerInvitation("accept");
    }

    [When("the other speaker declines the invitation")]
    public async Task WhenTheOtherSpeakerDeclinesTheInvitation()
    {
        state.SignInAsOtherSpeaker();
        await AnswerInvitation("decline");
    }

    [When("further speaker {int} accepts the invitation")]
    public async Task WhenFurtherSpeakerAcceptsTheInvitation(int number)
    {
        state.SignInAsFurtherSpeaker(number);
        await AnswerInvitation("accept");
    }

    [When("the speaker accepts the invitation")]
    public async Task WhenTheSpeakerAcceptsTheInvitation()
    {
        state.SignInAsSpeaker();
        await AnswerInvitation("accept");
    }

    [When("the speaker withdraws the invitation of the other speaker")]
    public async Task WhenTheSpeakerWithdrawsTheInvitation()
    {
        state.SignInAsSpeaker();
        await RemoveCoSpeaker(state.OtherSpeakerId);
    }

    [When("the speaker removes the other speaker as co-speaker")]
    public async Task WhenTheSpeakerRemovesTheOtherSpeakerAsCoSpeaker()
    {
        state.SignInAsSpeaker();
        await RemoveCoSpeaker(state.OtherSpeakerId);
    }

    [When("the speaker removes further speaker {int} as co-speaker")]
    public async Task WhenTheSpeakerRemovesFurtherSpeakerAsCoSpeaker(int number)
    {
        state.SignInAsSpeaker();
        await RemoveCoSpeaker(state.FurtherSpeakers[number - 1].SpeakerId);
    }

    [When("the other speaker tries to rename the talk to {string}")]
    public async Task WhenTheOtherSpeakerTriesToRenameTheTalk(string title)
    {
        state.SignInAsOtherSpeaker();

        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/talks/{state.TalkId}",
            new EditTalkDto(title, "An overview of Domain-Driven Design", [])
        );
    }

    [When("the other speaker tries to submit the talk to the conference")]
    public async Task WhenTheOtherSpeakerTriesToSubmitTheTalk()
    {
        state.SignInAsOtherSpeaker();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/talks/{state.TalkId}/submissions",
            new SubmitTalkToConferenceDto(state.ConferenceId, state.TalkTypeId)
        );
    }

    [When("the other speaker tries to invite further speaker {int} as co-speaker")]
    public async Task WhenTheOtherSpeakerTriesToInviteFurtherSpeaker(int number)
    {
        state.SignInAsOtherSpeaker();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/talks/{state.TalkId}/co-speakers",
            new InviteCoSpeakerDto(state.FurtherSpeakers[number - 1].SpeakerId)
        );
    }

    [When("the other speaker tries to remove themselves as co-speaker")]
    public async Task WhenTheOtherSpeakerTriesToRemoveThemselves()
    {
        state.SignInAsOtherSpeaker();
        await RemoveCoSpeaker(state.OtherSpeakerId);
    }

    [Then("the talk has {int} co-speaker(s)")]
    public async Task ThenTheTalkHasCoSpeakers(int expectedCount)
    {
        // Straight from the database — confirms the projection landed in MongoDB.
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkDocumentRepository>();
                var stored = await repository.GetById(state.TalkId);
                return stored?.CoSpeakerIds.Count == expectedCount ? stored : null;
            },
            $"Talk {state.TalkId} having {expectedCount} co-speaker(s) in the database"
        );
        Assert.Equal(expectedCount, document.CoSpeakerIds.Count);

        // And through the API's own read path.
        state.SignInAsSpeaker();
        var talk = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/talks/{state.TalkId}");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadFromJsonAsync<GetTalkByIdDto>(
                    ResponseJsonOptions
                );
                return body?.CoSpeakerIds.Count == expectedCount ? body : null;
            },
            $"GET /api/talks/{state.TalkId} returning {expectedCount} co-speaker(s)"
        );
        Assert.Equal(expectedCount, talk.CoSpeakerIds.Count);
    }

    [Then("the talk has {int} pending invitation(s)")]
    public async Task ThenTheTalkHasPendingInvitations(int expectedCount)
    {
        // Straight from the database — confirms the projection landed in MongoDB.
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkDocumentRepository>();
                var stored = await repository.GetById(state.TalkId);
                return stored?.InvitedSpeakerIds.Count == expectedCount ? stored : null;
            },
            $"Talk {state.TalkId} having {expectedCount} pending invitation(s) in the database"
        );
        Assert.Equal(expectedCount, document.InvitedSpeakerIds.Count);

        // And through the API's own read path.
        state.SignInAsSpeaker();
        var talk = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync($"/api/talks/{state.TalkId}");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadFromJsonAsync<GetTalkByIdDto>(
                    ResponseJsonOptions
                );
                return body?.InvitedSpeakerIds.Count == expectedCount ? body : null;
            },
            $"GET /api/talks/{state.TalkId} returning {expectedCount} pending invitation(s)"
        );
        Assert.Equal(expectedCount, talk.InvitedSpeakerIds.Count);
    }

    [Then("the other speaker eventually sees an invitation to the talk titled {string}")]
    public async Task ThenTheOtherSpeakerSeesAnInvitation(string title)
    {
        state.SignInAsOtherSpeaker();

        var invitation = await Eventually.Succeeds(
            async () => (await GetInvitations()).FirstOrDefault(i => i.TalkId == state.TalkId),
            $"An invitation to talk {state.TalkId} appearing for the other speaker"
        );

        Assert.Equal(title, invitation.Title);
        Assert.Equal(state.SpeakerId, invitation.OwnerSpeakerId);
    }

    [Then("the other speaker eventually has no invitations")]
    public async Task ThenTheOtherSpeakerHasNoInvitations()
    {
        // Wait for the projection first, otherwise "not listed yet" would pass for the wrong reason.
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkDocumentRepository>();
                var stored = await repository.GetById(state.TalkId);
                return
                    stored is not null
                    && !stored.InvitedSpeakerIds.Contains(state.OtherSpeakerId.ToString())
                    ? stored
                    : null;
            },
            $"Talk {state.TalkId} dropping the other speaker's invitation in the database"
        );

        state.SignInAsOtherSpeaker();
        Assert.Empty(await GetInvitations());
    }

    [Then("the other speaker is told about {int} invitation(s)")]
    public async Task ThenTheOtherSpeakerIsToldAboutInvitations(int expectedCount)
    {
        state.SignInAsOtherSpeaker();

        var notifications = await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync("/api/talks/notifications");
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadFromJsonAsync<GetTalkNotificationsDto>(
                    ResponseJsonOptions
                );
                return body?.InvitationCount == expectedCount ? body : null;
            },
            $"The other speaker's notifications counting {expectedCount} invitation(s)"
        );

        // An invitation is not news about a decision or a schedule.
        Assert.Equal(0, notifications.NewCount);
    }

    [Then("the other speaker eventually sees the talk in their talks as a co-speaker")]
    public async Task ThenTheOtherSpeakerSeesTheTalkAsCoSpeaker()
    {
        var document = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkDocumentRepository>();
                var stored = await repository.GetById(state.TalkId);
                return stored?.CoSpeakerIds.Contains(state.OtherSpeakerId.ToString()) == true
                    ? stored
                    : null;
            },
            $"Talk {state.TalkId} listing the other speaker as co-speaker in the database"
        );
        Assert.Equal(state.SpeakerId.ToString(), document.SpeakerId);

        state.SignInAsOtherSpeaker();
        var listed = await Eventually.Succeeds(
            async () => await FindInMyTalks(state.TalkId),
            $"Talk {state.TalkId} appearing in the other speaker's talks"
        );
        Assert.False(listed.IsOwner);
        Assert.Equal(state.SpeakerId, listed.SpeakerId);
        Assert.Contains(state.OtherSpeakerId, listed.CoSpeakerIds);
    }

    [Then("the other speaker eventually no longer sees the talk in their talks")]
    public async Task ThenTheOtherSpeakerNoLongerSeesTheTalk()
    {
        // Wait for the projection first, otherwise "not listed yet" would pass for the wrong reason.
        await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ITalkDocumentRepository>();
                var stored = await repository.GetById(state.TalkId);
                return
                    stored is not null
                    && !stored.CoSpeakerIds.Contains(state.OtherSpeakerId.ToString())
                    ? stored
                    : null;
            },
            $"Talk {state.TalkId} dropping the other speaker from its co-speakers in the database"
        );

        state.SignInAsOtherSpeaker();
        Assert.Null(await FindInMyTalks(state.TalkId));
    }

    [Then("the other speaker can view the talk")]
    public async Task ThenTheOtherSpeakerCanViewTheTalk()
    {
        state.SignInAsOtherSpeaker();

        var response = await httpClient.GetAsync($"/api/talks/{state.TalkId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var talk = await response.Content.ReadFromJsonAsync<GetTalkByIdDto>(ResponseJsonOptions);
        Assert.NotNull(talk);
        Assert.Equal(state.SpeakerId, talk.SpeakerId);
        Assert.Contains(state.OtherSpeakerId, talk.CoSpeakerIds);
    }

    [Then("the conference has the talk with the co-speaker {string} and biography {string}")]
    public async Task ThenTheConferenceHasTheTalkWithTheCoSpeaker(
        string expectedName,
        string expectedBiography
    )
    {
        var document = await WaitForConferenceTalk();

        var coSpeaker = Assert.Single(document.CoSpeakers);
        Assert.Equal(state.OtherSpeakerId.ToString(), coSpeaker.SpeakerId);
        Assert.Equal(expectedName, $"{coSpeaker.FirstName} {coSpeaker.LastName}".Trim());
        Assert.Equal(expectedBiography, coSpeaker.Biography);

        var body = await GetConferenceTalksBody(b =>
            b.Contains(expectedName, StringComparison.Ordinal)
        );
        Assert.Contains(expectedName, body, StringComparison.Ordinal);
    }

    [Then("the conference has the talk without co-speakers")]
    public async Task ThenTheConferenceHasTheTalkWithoutCoSpeakers()
    {
        var document = await WaitForConferenceTalk();
        Assert.Empty(document.CoSpeakers);

        var body = await GetConferenceTalksBody(_ => true);
        Assert.DoesNotContain("John Smith", body, StringComparison.Ordinal);
    }

    [Then("the conference still has the talk with exactly the co-speaker {string}")]
    public async Task ThenTheConferenceStillHasTheTalkWithExactlyTheCoSpeaker(string expectedName)
    {
        // The submission is a snapshot: removing or adding co-speakers on the talk afterwards must
        // not rewrite it.
        var document = await WaitForConferenceTalk();

        var coSpeaker = Assert.Single(document.CoSpeakers);
        Assert.Equal(expectedName, $"{coSpeaker.FirstName} {coSpeaker.LastName}".Trim());

        var body = await GetConferenceTalksBody(_ => true);
        Assert.Contains(expectedName, body, StringComparison.Ordinal);
        Assert.DoesNotContain("Further1", body, StringComparison.Ordinal);
    }

    // For co-speakers who do have a profile: the Talk context only accepts them once it knows them.
    private async Task InviteKnownCoSpeaker(Guid coSpeakerId)
    {
        await SpeakerReplication.WaitUntilTalkContextKnows(coSpeakerId);
        await InviteCoSpeaker(coSpeakerId);
    }

    private async Task InviteCoSpeaker(Guid coSpeakerId)
    {
        state.SignInAsSpeaker();

        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/talks/{state.TalkId}/co-speakers",
            new InviteCoSpeakerDto(coSpeakerId)
        );
    }

    // The invited speaker must be signed in already.
    private async Task AnswerInvitation(string answer)
    {
        // The invitation is projected asynchronously; answering is possible from the event store at once.
        state.LastResponse = await httpClient.PostAsync(
            $"/api/talks/{state.TalkId}/invitation/{answer}",
            null
        );
    }

    private async Task RemoveCoSpeaker(Guid coSpeakerId)
    {
        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/talks/{state.TalkId}/co-speakers/{coSpeakerId}"
        );
    }

    private async Task<IReadOnlyList<GetCoSpeakerInvitationsDto>> GetInvitations()
    {
        var response = await httpClient.GetAsync("/api/talks/invitations");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var invitations = await response.Content.ReadFromJsonAsync<
            List<GetCoSpeakerInvitationsDto>
        >(ResponseJsonOptions);
        return invitations ?? [];
    }

    private async Task<GetMyTalksDto?> FindInMyTalks(Guid talkId)
    {
        var response = await httpClient.GetAsync("/api/talks/my-talks?page=1&pageSize=50");
        if (response.StatusCode != HttpStatusCode.OK)
            return null;

        var page = await response.Content.ReadFromJsonAsync<PagedResult<GetMyTalksDto>>(
            ResponseJsonOptions
        );
        return page?.Items.FirstOrDefault(t => t.Id == talkId);
    }

    private Task<ConferenceTalkDocument> WaitForConferenceTalk() =>
        Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<ConferenceTalkRepository>();
                return await repository.Get(state.ConferenceId, state.TalkId);
            },
            $"Talk {state.TalkId} appearing in conference {state.ConferenceId}"
        );

    private async Task<string> GetConferenceTalksBody(Func<string, bool> matches)
    {
        state.SignInAsOrganizer();

        return await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/talks"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var body = await response.Content.ReadAsStringAsync();
                return matches(body) ? body : null;
            },
            $"GET /api/conferences/{state.ConferenceId}/talks returning the expected talk"
        );
    }
}
