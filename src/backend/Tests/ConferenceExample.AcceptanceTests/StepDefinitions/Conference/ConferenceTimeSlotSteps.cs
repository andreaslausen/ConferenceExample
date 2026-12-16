using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.AddTimeSlot;
using ConferenceExample.Conference.Application.GetConferenceTimeSlots;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Adding and removing time slots of a conference. The time slot list is projected
/// asynchronously, so it is read back both from the read model in the database and through the
/// API, polling for both.
/// </summary>
[Binding]
public class ConferenceTimeSlotSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Given("the organizer has added the time slot from {string} to {string} to the conference")]
    public async Task GivenTheOrganizerHasAddedTheTimeSlotToTheConference(string start, string end)
    {
        await WhenTheOrganizerAddsTheTimeSlotToTheConference(start, end);
        Assert.Equal(HttpStatusCode.Created, state.LastResponse.StatusCode);
    }

    [When("the organizer adds the time slot from {string} to {string} to the conference")]
    public async Task WhenTheOrganizerAddsTheTimeSlotToTheConference(string start, string end)
    {
        state.SignInAsOrganizer();
        await PostTimeSlot(start, end);

        if (state.LastResponse.StatusCode == HttpStatusCode.Created)
        {
            var timeSlot = await state.LastResponse.Content.ReadFromJsonAsync<TimeSlotAddedDto>(
                ResponseJsonOptions
            );
            Assert.NotNull(timeSlot);
            state.TimeSlotIds[start] = timeSlot.TimeSlotId;
        }
    }

    [When(
        "the other organizer tries to add the time slot from {string} to {string} to the conference"
    )]
    public async Task WhenTheOtherOrganizerTriesToAddTheTimeSlotToTheConference(
        string start,
        string end
    )
    {
        state.SignInAsOtherOrganizer();
        await PostTimeSlot(start, end);
    }

    [When("the organizer removes the time slot starting at {string} from the conference")]
    public async Task WhenTheOrganizerRemovesTheTimeSlotFromTheConference(string start)
    {
        state.SignInAsOrganizer();

        state.LastResponse = await httpClient.DeleteAsync(
            $"/api/conferences/{state.ConferenceId}/time-slots/{state.TimeSlotIds[start]}"
        );
    }

    [Then("the time slot is added with status {int}")]
    public void ThenTheTimeSlotIsAddedWithStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then("the time slot is removed with status {int}")]
    public void ThenTheTimeSlotIsRemovedWithStatus(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then("the conference has the time slots {string}")]
    public async Task ThenTheConferenceHasTheTimeSlots(string expectedTimeSlots) =>
        await AssertConferenceTimeSlots(
            expectedTimeSlots
                .Split(',', StringSplitOptions.TrimEntries)
                .Select(ParseTimeSlot)
                .ToList()
        );

    [Then("the conference has no time slots")]
    public async Task ThenTheConferenceHasNoTimeSlots() => await AssertConferenceTimeSlots([]);

    private async Task PostTimeSlot(string start, string end) =>
        state.LastResponse = await httpClient.PostAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/time-slots",
            new AddTimeSlotDto
            {
                Start = DateTimeOffset.Parse(start),
                End = DateTimeOffset.Parse(end),
            }
        );

    private static (DateTimeOffset Start, DateTimeOffset End) ParseTimeSlot(string text)
    {
        var parts = text.Split(" - ", StringSplitOptions.TrimEntries);
        return (DateTimeOffset.Parse(parts[0]), DateTimeOffset.Parse(parts[1]));
    }

    private async Task AssertConferenceTimeSlots(
        List<(DateTimeOffset Start, DateTimeOffset End)> expected
    )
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

                var actual = result
                    .Value.TimeSlots.Select(s => (s.Start, s.End))
                    .OrderBy(s => s.Start)
                    .ToList();
                return actual.SequenceEqual(expected) ? actual : null;
            },
            $"Conference {state.ConferenceId} read model having {expected.Count} time slot(s)"
        );

        // Read path: routing, controller and DTO mapping, in chronological order.
        state.SignInAsOrganizer();
        await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/time-slots"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var timeSlots = await response.Content.ReadFromJsonAsync<
                    List<GetConferenceTimeSlotsDto>
                >(ResponseJsonOptions);
                var actual = timeSlots?.Select(s => (s.Start, s.End)).ToList();
                return actual is not null && actual.SequenceEqual(expected) ? actual : null;
            },
            $"GET /api/conferences/{state.ConferenceId}/time-slots returning {expected.Count} time slot(s)"
        );
    }
}
