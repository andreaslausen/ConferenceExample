using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using Microsoft.Extensions.DependencyInjection;
using ConferenceSpeakerReplica = ConferenceExample.Conference.Persistence.Projections.ISpeakerDocumentRepository;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// The Talk and Conference contexts each keep an asynchronously updated copy of the speakers.
/// Talk steps that need a speaker to be known there — creating a talk, adding a co-speaker,
/// submitting — wait for the copy first instead of racing the projection.
/// </summary>
public static class SpeakerReplication
{
    public static Task WaitUntilTalkContextKnows(Guid speakerId) =>
        Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var replica = scope.ServiceProvider.GetRequiredService<ISpeakerReplica>();
                return await replica.Exists(new SpeakerId(new GuidV7(speakerId))) ? "known" : null;
            },
            $"Speaker {speakerId} being replicated to the Talk context"
        );

    public static Task WaitUntilConferenceContextKnows(Guid speakerId) =>
        Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var replica = scope.ServiceProvider.GetRequiredService<ConferenceSpeakerReplica>();
                return await replica.GetById(speakerId);
            },
            $"Speaker {speakerId} being replicated to the Conference context"
        );
}
