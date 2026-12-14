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

namespace ConferenceExample.Conference.Persistence.EventHandlers;

/// <summary>
/// Receives submissions from the Talk BC and keeps the Conference BC's denormalized
/// ConferenceTalkDocument read model in step with the conference's own decisions about them
/// (accept, reject, schedule, assign a room).
///
/// What a talk says is snapshotted once, when the submission is registered — including who was
/// involved: the owner and the co-speakers named in the submission event, each with the name and
/// biography from this context's own speaker projection. The Talk BC's later edit events (and its
/// co-speaker changes) are deliberately not subscribed to: a conference reviews and schedules what
/// was submitted, not whatever the talk has since become.
/// </summary>
public class TalkEventHandler(
    IConferenceTalkDocumentRepository readModelRepository,
    ISpeakerDocumentRepository speakerReplica,
    IConferenceRepository conferenceRepository,
    IEventOutbox outbox
)
{
    public async Task HandleTalkSubmittedToConference(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<TalkSubmittedToConferencePayload>(
            storedEvent.Payload
        );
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
                $"Conference {payload.ConferenceId} does not exist."
            );
            return;
        }

        var conference = conferenceResult.Value;
        var talk = new TalkId(new GuidV7(talkId));

        // Events are delivered at least once, so this may be a redelivery of a submission that is
        // already registered. Registering it again would only make the conference reject it as a
        // duplicate and tell the speaker their (successful) submission failed.
        var registered = conference.Talks.Any(t => t.Id == talk);
        if (!registered)
        {
            conference.SubmitTalk(talk, new TalkTypeId(new GuidV7(payload.TalkTypeId)));

            // Read before saving: Save clears the uncommitted events.
            registered = conference
                .GetUncommittedEvents()
                .OfType<TalkSubmissionRegisteredEvent>()
                .Any();

            await conferenceRepository.Save(conference);
        }

        // Conference turns a submission away with a TalkSubmissionRejectedEvent instead — the talk
        // never entered review, so it gets no read model here either.
        if (!registered)
            return;

        var speaker = await speakerReplica.GetById(payload.SpeakerId);

        // Submissions stored before co-speakers existed carry no list at all.
        var coSpeakers = new List<ConferenceTalkCoSpeakerDocument>();
        foreach (var coSpeakerId in (payload.CoSpeakerIds ?? []).Distinct())
        {
            var coSpeaker = await speakerReplica.GetById(coSpeakerId);
            coSpeakers.Add(
                new ConferenceTalkCoSpeakerDocument
                {
                    SpeakerId = coSpeakerId.ToString(),
                    FirstName = coSpeaker?.FirstName ?? string.Empty,
                    LastName = coSpeaker?.LastName ?? string.Empty,
                    Biography = coSpeaker?.Biography ?? string.Empty,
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
            SpeakerFirstName = speaker?.FirstName ?? string.Empty,
            SpeakerLastName = speaker?.LastName ?? string.Empty,
            SpeakerBiography = speaker?.Biography ?? string.Empty,
            CoSpeakers = coSpeakers,
            TalkTypeId = payload.TalkTypeId.ToString(),
            Tags = payload.Tags,
            Status = TalkStatus.Submitted.ToString(),
            SubmittedAt = storedEvent.OccurredAt,
            LastModifiedAt = storedEvent.OccurredAt,
            Version = 0,
        };

        await readModelRepository.Save(newReadModel);
    }

    public Task HandleTalkAccepted(StoredEvent storedEvent) =>
        UpdateTalk(storedEvent, (document, _) => document.Status = TalkStatus.Accepted.ToString());

    public Task HandleTalkRejected(StoredEvent storedEvent) =>
        UpdateTalk(storedEvent, (document, _) => document.Status = TalkStatus.Rejected.ToString());

    public async Task HandleTalkScheduled(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<TalkScheduledPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        await UpdateTalk(storedEvent, (document, _) =>
        {
            document.SlotStart = payload.TalkStart;
            document.SlotEnd = payload.TalkEnd;
        });
    }

    public async Task HandleTalkAssignedToRoom(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<TalkAssignedToRoomPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        await UpdateTalk(storedEvent, (document, _) =>
        {
            document.RoomId = payload.RoomId.ToString();
            document.RoomName = payload.RoomName;
        });
    }

    /// <summary>
    /// All conference-side talk events are raised on the conference's stream, so the aggregate id
    /// identifies the conference and the payload names the talk within it.
    /// </summary>
    private async Task UpdateTalk(
        StoredEvent storedEvent,
        Action<ConferenceTalkDocument, StoredEvent> apply
    )
    {
        var payload = JsonSerializer.Deserialize<TalkIdPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.Get(storedEvent.AggregateId, payload.TalkId);
        if (readModel is null)
        {
            // The talk's document is written when its submission is registered, from an event on
            // the talk's own stream. If that has to be retried, this conference-side event can
            // overtake it; failing here retries this delivery too, instead of dropping the update.
            throw new InvalidOperationException(
                $"Talk {payload.TalkId} of conference {storedEvent.AggregateId} has not been projected yet."
            );
        }

        apply(readModel, storedEvent);
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    // Constructs a TalkSubmissionRejectedEvent and queues it in the outbox, bypassing the event
    // store entirely — there is no Conference aggregate instance to raise it from, so nothing is
    // (or should be) appended to a stream. Talk's TalkSubmissionEventHandler reads only
    // payload.TalkId and payload.Reason plus the aggregate id, so the version here is never
    // observed downstream. The id is derived from conference and talk: if this handler runs again
    // for the same submission, the notification is queued only once.
    private Task EnqueueSubmissionRejected(Guid conferenceId, Guid talkId, string reason) =>
        outbox.Enqueue(
            new StoredEvent(
                DeterministicId(conferenceId, talkId),
                conferenceId,
                nameof(TalkSubmissionRejectedEvent),
                JsonSerializer.Serialize(new { TalkId = talkId, Reason = reason }),
                DateTimeOffset.UtcNow,
                -1
            )
        );

    private static Guid DeterministicId(Guid conferenceId, Guid talkId)
    {
        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes($"{nameof(TalkSubmissionRejectedEvent)}:{conferenceId}:{talkId}")
        );
        return Convert.ToHexString(hash.AsSpan(0, 16)).ToGuid();
    }

    private record TalkSubmittedToConferencePayload(
        Guid ConferenceId,
        Guid TalkTypeId,
        Guid SpeakerId,
        string Title,
        string Abstract,
        List<string> Tags,
        List<Guid>? CoSpeakerIds
    );

    private record TalkIdPayload(Guid TalkId);

    private record TalkScheduledPayload(
        Guid TalkId,
        DateTimeOffset TalkStart,
        DateTimeOffset TalkEnd
    );

    private record TalkAssignedToRoomPayload(Guid TalkId, Guid RoomId, string RoomName);
}
