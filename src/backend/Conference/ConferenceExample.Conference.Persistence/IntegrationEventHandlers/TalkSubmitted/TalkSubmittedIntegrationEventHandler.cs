using System.Text.Json;
using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Persistence.IntegrationEvents;
using ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;
using ConferenceExample.Conference.Persistence.IntegrationEvents.Published;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEventHandlers.TalkSubmitted;

/// <summary>
/// Receives a submission from the Talk BC: has the conference register it and snapshots what the
/// talk says into the Conference BC's denormalized ConferenceTalkDocument read model.
///
/// What a talk says is snapshotted once, when the submission is registered — including who was
/// involved: the owner and the co-speakers named in the submission event, each with the name and
/// biography from this context's own speaker projection. While that projection does not know one of
/// them yet, the delivery fails and is retried. The Talk BC deliberately publishes no later edits
/// or co-speaker changes: a conference reviews and schedules what was submitted, not whatever the
/// talk has since become.
/// </summary>
public class TalkSubmittedIntegrationEventHandler(
    IConferenceTalkDocumentRepository readModelRepository,
    ISpeakerDocumentRepository speakerReplica,
    IConferenceRepository conferenceRepository,
    IConferenceEventStore conferenceEventStore,
    IIntegrationEventPublisher publisher
) : ITalkSubmittedIntegrationEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<TalkSubmittedIntegrationEvent>(
            storedEvent
        );

        var talkId = message.TalkId;
        var conferenceId = new ConferenceId(new GuidV7(message.ConferenceId));

        var conferenceResult = await conferenceRepository.GetById(conferenceId);
        if (conferenceResult.IsFailure)
        {
            // No Conference aggregate exists to raise a domain event from, so this isn't a fact
            // about Conference's own history — it's only an answer to the Talk BC.
            await PublishRejection(message);
            return;
        }

        var conference = conferenceResult.Value;
        var talk = new TalkId(new GuidV7(talkId));
        var submission = new SubmissionVersion(message.SubmissionVersion);

        // The deadline is judged by when the speaker submitted, not by when this handler gets to
        // it: a redelivery or a backlog must not turn a timely submission into a late one. Events
        // are delivered at least once, and the conference answers each submission only once.
        conference.SubmitTalk(
            talk,
            new TalkTypeId(new GuidV7(message.TalkTypeId)),
            message.SubmittedAt,
            submission
        );
        await conferenceRepository.Save(conference);

        // A submission that was turned away never entered review, and one that was withdrawn since
        // has left it: neither gets a read model.
        if (!conference.HoldsSubmission(talk, submission))
            return;

        var speaker = await GetSpeaker(message.SpeakerId);

        var coSpeakers = new List<ConferenceTalkCoSpeakerDocument>();
        foreach (var coSpeakerId in message.CoSpeakerIds.Distinct())
        {
            var coSpeaker = await GetSpeaker(coSpeakerId);
            coSpeakers.Add(
                new ConferenceTalkCoSpeakerDocument
                {
                    SpeakerId = coSpeakerId.ToString(),
                    FirstName = coSpeaker.FirstName,
                    LastName = coSpeaker.LastName,
                    Biography = coSpeaker.Biography,
                    Company = coSpeaker.Company,
                    Links = coSpeaker.Links,
                }
            );
        }

        var newReadModel = new ConferenceTalkDocument
        {
            Id = ConferenceTalkDocument.BuildId(message.ConferenceId, talkId),
            TalkId = talkId.ToString(),
            ConferenceId = message.ConferenceId.ToString(),
            Title = message.Title,
            Abstract = message.Abstract,
            SpeakerId = message.SpeakerId.ToString(),
            SpeakerFirstName = speaker.FirstName,
            SpeakerLastName = speaker.LastName,
            SpeakerBiography = speaker.Biography,
            SpeakerCompany = speaker.Company,
            SpeakerLinks = speaker.Links,
            CoSpeakers = coSpeakers,
            TalkTypeId = message.TalkTypeId.ToString(),
            Tags = message.Tags,
            Language = message.Language,
            Level = message.Level,
            OrganizerNotes = message.OrganizerNotes,
            Status = TalkStatus.Submitted.ToString(),
            SubmittedAt = message.SubmittedAt,
            LastModifiedAt = message.SubmittedAt,
            Version = await GetRegistrationVersion(conferenceId, talk),
        };

        await readModelRepository.Save(newReadModel);
    }

    // Where on the conference's stream the submission begins. The conference's own events are delivered
    // independently of this one, so a decision on an earlier, withdrawn submission can still be on
    // its way; starting from here, the document ignores it. The talk is in review, so its last
    // registration is the one of this submission, also if this is a repeat.
    private async Task<long> GetRegistrationVersion(ConferenceId conferenceId, TalkId talk)
    {
        var events = await conferenceEventStore.GetEvents(conferenceId.Value);
        return events
            .Last(e =>
                e.EventType == nameof(TalkSubmissionRegisteredEvent)
                && TalkOf(JsonSerializer.Deserialize<TalkSubmissionRegisteredEvent>(e.Payload)!)
                    == talk
            )
            .Version;
    }

    private static TalkId TalkOf(TalkSubmissionRegisteredEvent registered) =>
        new(new GuidV7(registered.TalkId));

    // The copy is filled from the speaker's own events, so it can lag behind the submission. The
    // snapshot is taken only once: better to fail and try again than to keep a speaker without a
    // name. It will arrive, as only speakers with a profile can submit or be co-speakers.
    private async Task<SpeakerDocument> GetSpeaker(Guid speakerId) =>
        await speakerReplica.GetById(speakerId)
        ?? throw new InvalidOperationException($"Speaker {speakerId} has not been projected yet.");

    // The id is derived from conference, talk and submission: if this handler runs again for the
    // same submission, the answer is published only once, and a later submission gets its own.
    private Task PublishRejection(TalkSubmittedIntegrationEvent submitted) =>
        publisher.Publish(
            IntegrationEventSerializer.ToMessage(
                new SubmissionRejectedIntegrationEvent(
                    submitted.ConferenceId,
                    submitted.TalkId,
                    submitted.SubmissionVersion,
                    $"Conference {submitted.ConferenceId} does not exist.",
                    nameof(SubmissionRejectionReason.ConferenceNotFound)
                ),
                submitted.ConferenceId,
                // There is no conference stream this answer could have a version of.
                sourceVersion: -1,
                DateTimeOffset.UtcNow,
                DeterministicMessageId.From(
                    SubmissionRejectedIntegrationEvent.EventType,
                    submitted.ConferenceId,
                    submitted.TalkId,
                    submitted.SubmissionVersion
                )
            )
        );
}
