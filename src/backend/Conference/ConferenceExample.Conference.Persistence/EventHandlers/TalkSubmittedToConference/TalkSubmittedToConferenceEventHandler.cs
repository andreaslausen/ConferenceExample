using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.Extensions;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkSubmittedToConference;

/// <summary>
/// Receives a submission from the Talk BC: has the conference register it and snapshots what the
/// talk says into the Conference BC's denormalized ConferenceTalkDocument read model.
///
/// What a talk says is snapshotted once, when the submission is registered — including who was
/// involved: the owner and the co-speakers named in the submission event, each with the name and
/// biography from this context's own speaker projection. While that projection does not know one of
/// them yet, the delivery fails and is retried. The Talk BC's later edit events (and its
/// co-speaker changes) are deliberately not subscribed to: a conference reviews and schedules what
/// was submitted, not whatever the talk has since become.
/// </summary>
public class TalkSubmittedToConferenceEventHandler(
    IConferenceTalkDocumentRepository readModelRepository,
    ISpeakerDocumentRepository speakerReplica,
    IConferenceRepository conferenceRepository,
    IEventOutbox outbox
) : ITalkSubmittedToConferenceEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        // The Talk BC raised this on the talk's own stream, so the aggregate id is the talk.
        var talkId = storedEvent.AggregateId;
        var conferenceId = new ConferenceId(new GuidV7(payload.ConferenceId));

        var conferenceResult = await conferenceRepository.GetById(conferenceId);
        if (conferenceResult.IsFailure)
        {
            // No Conference aggregate exists to raise a domain event from, so this isn't a fact
            // about Conference's own history — it's purely an integration notification back to
            // Talk, queued in the outbox rather than appended to Conference's event store.
            await EnqueueSubmissionRejected(
                payload.ConferenceId,
                talkId,
                storedEvent.Version,
                $"Conference {payload.ConferenceId} does not exist.",
                nameof(SubmissionRejectionReason.ConferenceNotFound)
            );
            return;
        }

        var conference = conferenceResult.Value;
        var talk = new TalkId(new GuidV7(talkId));
        var submission = new SubmissionVersion(storedEvent.Version);

        // The deadline is judged by when the speaker submitted, not by when this handler gets to
        // it: a redelivery or a backlog must not turn a timely submission into a late one. Events
        // are delivered at least once, and the conference answers each submission only once.
        conference.SubmitTalk(
            talk,
            new TalkTypeId(new GuidV7(payload.TalkTypeId)),
            storedEvent.OccurredAt,
            submission
        );
        await conferenceRepository.Save(conference);

        // A submission that was turned away never entered review, and one that was withdrawn since
        // has left it: neither gets a read model.
        if (!conference.HoldsSubmission(talk, submission))
            return;

        var speaker = await GetSpeaker(payload.SpeakerId);

        // Submissions stored before co-speakers existed carry no list at all.
        var coSpeakers = new List<ConferenceTalkCoSpeakerDocument>();
        foreach (var coSpeakerId in (payload.CoSpeakerIds ?? []).Distinct())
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
            Id = ConferenceTalkDocument.BuildId(payload.ConferenceId, talkId),
            TalkId = talkId.ToString(),
            ConferenceId = payload.ConferenceId.ToString(),
            Title = payload.Title,
            Abstract = payload.Abstract,
            SpeakerId = payload.SpeakerId.ToString(),
            SpeakerFirstName = speaker.FirstName,
            SpeakerLastName = speaker.LastName,
            SpeakerBiography = speaker.Biography,
            SpeakerCompany = speaker.Company,
            SpeakerLinks = speaker.Links,
            CoSpeakers = coSpeakers,
            TalkTypeId = payload.TalkTypeId.ToString(),
            Tags = payload.Tags,
            Language = payload.Language,
            Level = payload.Level,
            OrganizerNotes = payload.OrganizerNotes,
            Status = TalkStatus.Submitted.ToString(),
            SubmittedAt = storedEvent.OccurredAt,
            LastModifiedAt = storedEvent.OccurredAt,
            Version = 0,
        };

        await readModelRepository.Save(newReadModel);
    }

    // The copy is filled from the speaker's own events, so it can lag behind the submission. The
    // snapshot is taken only once: better to fail and try again than to keep a speaker without a
    // name. It will arrive, as only speakers with a profile can submit or be co-speakers.
    private async Task<SpeakerDocument> GetSpeaker(Guid speakerId) =>
        await speakerReplica.GetById(speakerId)
        ?? throw new InvalidOperationException($"Speaker {speakerId} has not been projected yet.");

    // Constructs a TalkSubmissionRejectedEvent and queues it in the outbox, bypassing the event
    // store entirely — there is no Conference aggregate instance to raise it from, so nothing is
    // (or should be) appended to a stream. Talk's TalkSubmissionRejectedEventHandler reads only
    // the payload plus the aggregate id, so the version here is never observed downstream. The id is
    // derived from conference, talk and submission: if this handler runs again for the same
    // submission, the notification is queued only once, and a later submission gets its own.
    private Task EnqueueSubmissionRejected(
        Guid conferenceId,
        Guid talkId,
        long submissionVersion,
        string reason,
        string reasonCode
    ) =>
        outbox.Enqueue(
            new StoredEvent(
                DeterministicId(conferenceId, talkId, submissionVersion),
                conferenceId,
                nameof(TalkSubmissionRejectedEvent),
                JsonSerializer.Serialize(
                    new
                    {
                        TalkId = talkId,
                        Reason = reason,
                        ReasonCode = reasonCode,
                        SubmissionVersion = submissionVersion,
                    }
                ),
                DateTimeOffset.UtcNow,
                -1
            )
        );

    private static Guid DeterministicId(Guid conferenceId, Guid talkId, long submissionVersion)
    {
        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(
                $"{nameof(TalkSubmissionRejectedEvent)}:{conferenceId}:{talkId}:{submissionVersion}"
            )
        );
        return Convert.ToHexString(hash.AsSpan(0, 16)).ToGuid();
    }

    private record Payload(
        Guid ConferenceId,
        Guid TalkTypeId,
        Guid SpeakerId,
        string Title,
        string Abstract,
        List<string> Tags,
        List<Guid>? CoSpeakerIds,
        // Language, level and notes are missing from submissions stored before they existed.
        string? Language = null,
        string? Level = null,
        string? OrganizerNotes = null
    );
}
