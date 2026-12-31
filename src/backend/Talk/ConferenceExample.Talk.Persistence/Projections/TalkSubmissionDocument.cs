using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Talk.Persistence.Projections;

/// <summary>
/// One talk's submission to one conference, keyed by both so a talk can be submitted to several
/// conferences. Content is the snapshot the talk was submitted with; status is projected from the
/// Conference BC's integration events.
/// </summary>
public class TalkSubmissionDocument
{
    public const string CollectionName = "talk_submission_readmodels";

    public static string BuildId(Guid talkId, Guid conferenceId) => $"{talkId}_{conferenceId}";

    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("talkId")]
    [BsonRepresentation(BsonType.String)]
    public string TalkId { get; set; } = string.Empty;

    [BsonElement("conferenceId")]
    [BsonRepresentation(BsonType.String)]
    public string ConferenceId { get; set; } = string.Empty;

    [BsonElement("talkTypeId")]
    [BsonRepresentation(BsonType.String)]
    public string TalkTypeId { get; set; } = string.Empty;

    [BsonElement("speakerId")]
    [BsonRepresentation(BsonType.String)]
    public string SpeakerId { get; set; } = string.Empty;

    /// <summary>
    /// Which submission of the talk this is: the version of the talk stream event that submitted
    /// it. The conference names it in its answer, so that an answer is applied to the submission it
    /// is about. Empty for submissions from before it was recorded.
    /// </summary>
    [BsonElement("submissionVersion")]
    public long? SubmissionVersion { get; set; }

    /// <summary>
    /// Counts the writes to this document. The talk's own events and the conference's messages are
    /// delivered in parallel and both change it, so a write only succeeds on the state it was based
    /// on (see <see cref="ITalkSubmissionDocumentRepository.Update"/>).
    /// </summary>
    [BsonElement("revision")]
    public long Revision { get; set; }

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Version of the Conference stream event that last decided on the submission (accepted or
    /// rejected), so a repeated or late decision does not undo a newer one. The organizer may change
    /// their mind until the program is published.
    /// </summary>
    [BsonElement("decisionVersion")]
    public long DecisionVersion { get; set; } = -1;

    /// <summary>
    /// The organizer's reason for rejecting the submission, if they gave one (the conference's
    /// <c>SubmissionDecided</c> integration event). Cleared when the talk is accepted afterwards. Not to be confused
    /// with <see cref="Reason"/>, the technical reason a submission was turned away.
    /// </summary>
    [BsonElement("decisionReason")]
    public string? DecisionReason { get; set; }

    [BsonElement("reason")]
    public string? Reason { get; set; }

    /// <summary>
    /// Names why the conference turned the submission away (its <c>SubmissionRejectionReason</c>),
    /// so the speaker's side can show a message of its own. Empty for submissions that were refused
    /// before the code existed.
    /// </summary>
    [BsonElement("reasonCode")]
    public string? ReasonCode { get; set; }

    /// <summary>
    /// The speaker took the submission back. The document stays as a marker so that conference
    /// events still on their way for this submission find it and are dropped, instead of being
    /// retried as "not projected yet". It is not listed any more, and a new submission of the talk
    /// to the same conference replaces it.
    /// </summary>
    [BsonElement("withdrawn")]
    public bool Withdrawn { get; set; }

    /// <summary>
    /// The speaker asked for the submission back and the conference has not answered yet. The
    /// status stays whatever the conference last said.
    /// </summary>
    [BsonElement("withdrawalRequested")]
    public bool WithdrawalRequested { get; set; }

    /// <summary>
    /// When the conference last refused to give the submission back. A later request does not clear
    /// it, so a change of this value tells the speaker's side that a request has been refused, even
    /// if the status has moved on since.
    /// </summary>
    [BsonElement("withdrawalRefusedAt")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset? WithdrawalRefusedAt { get; set; }

    /// <summary>
    /// Version of the talk stream event that last submitted, requested or kept the submission, so a
    /// repeated or late withdrawal event does not undo a newer one.
    /// </summary>
    [BsonElement("withdrawalVersion")]
    public long WithdrawalVersion { get; set; } = -1;

    [BsonElement("submittedAt")]
    public DateTimeOffset SubmittedAt { get; set; }

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("abstract")]
    public string Abstract { get; set; } = string.Empty;

    [BsonElement("tags")]
    public List<string> Tags { get; set; } = new();

    // Where and when the conference scheduled the talk, projected from the Conference BC's
    // scheduling events. Empty until the organizer has scheduled it.
    [BsonElement("slotStart")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset? SlotStart { get; set; }

    [BsonElement("slotEnd")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset? SlotEnd { get; set; }

    [BsonElement("roomName")]
    public string? RoomName { get; set; }

    /// <summary>
    /// Version of the Conference stream event that last set the schedule, so a repeated or late
    /// scheduling event does not undo a newer one.
    /// </summary>
    [BsonElement("scheduleVersion")]
    public long ScheduleVersion { get; set; } = -1;

    // When the speaker's side learned of the organizer's decision or of a change to the schedule
    // (the moment the event was projected, not when it was raised, so that a speaker who looks at
    // the talk before the projection caught up still gets told afterwards). Empty for submissions
    // that have not changed since this was introduced. Whether the speaker has seen it is kept per
    // speaker in <see cref="TalkSeenDocument"/>.
    [BsonElement("decisionChangedAt")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset? DecisionChangedAt { get; set; }

    [BsonElement("scheduleChangedAt")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset? ScheduleChangedAt { get; set; }
}
