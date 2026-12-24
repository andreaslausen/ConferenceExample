using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.RoomManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.TimeSlotManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Domain.ConferenceManagement;

public class Conference : AggregateRoot
{
    private readonly List<Talk> _talks = [];
    private readonly HashSet<WithdrawalRequestId> _answeredWithdrawalRequests = [];
    private readonly HashSet<(TalkId, SubmissionVersion)> _answeredSubmissions = [];
    private readonly List<TalkType> _talkTypes = [];
    private readonly List<Room> _rooms = [];
    private readonly List<TimeSlot> _timeSlots = [];

    public ConferenceId Id { get; private set; } = null!;
    public Text Name { get; private set; } = null!;
    public Time? ConferenceTime { get; private set; }
    public Location Location { get; private set; } = null!;
    public Text? Description { get; private set; }
    public Website? Website { get; private set; }

    /// <summary>Free text for speakers: what the conference wants to see in a submission.</summary>
    public Text? SpeakerNotes { get; private set; }

    /// <summary>
    /// The last moment a talk can be submitted. Without one, submissions are accepted for as long
    /// as the call for speakers is open.
    /// </summary>
    public DateTimeOffset? SubmissionDeadline { get; private set; }
    public OrganizerId OrganizerId { get; private set; } = null!;
    public ConferenceStatus Status { get; private set; }
    public bool IsDeleted { get; private set; }
    public IReadOnlyList<Talk> Talks => _talks;
    public IReadOnlyList<TalkType> TalkTypes => _talkTypes;
    public IReadOnlyList<Room> Rooms => _rooms;
    public IReadOnlyList<TimeSlot> TimeSlots => _timeSlots;

    private Conference() { }

    public static Conference LoadFromHistory(IEnumerable<IDomainEvent> events)
    {
        var conference = new Conference();
        conference.ReplayEvents(events);
        return conference;
    }

    public static Conference Create(
        ConferenceId id,
        Text name,
        Time? conferenceTime,
        Location location,
        OrganizerId organizerId,
        DateTimeOffset now,
        Text? description = null,
        Website? website = null,
        Text? speakerNotes = null,
        DateTimeOffset? submissionDeadline = null
    )
    {
        EnsureStartIsNotInThePast(conferenceTime, now);
        EnsureDeadlineIsNotInThePast(submissionDeadline, now);
        EnsureDeadlineIsNotAfterStart(submissionDeadline, conferenceTime);

        var conference = new Conference();
        conference.RaiseEvent(
            new ConferenceCreatedEvent(
                id.Value,
                DateTimeOffset.UtcNow,
                name.Value,
                conferenceTime?.Start,
                conferenceTime?.End,
                location.Name?.Value,
                location.Address.Street,
                location.Address.City,
                location.Address.State,
                location.Address.PostalCode,
                location.Address.Country,
                organizerId.Value,
                ConferenceStatus.Draft.ToString(),
                description?.Value,
                website?.Value,
                speakerNotes?.Value,
                submissionDeadline
            )
        );
        return conference;
    }

    /// <summary>Renames the conference. Possible until the program is published.</summary>
    public void Rename(Text name)
    {
        EnsureDetailsAreEditable();

        RaiseEvent(new ConferenceRenamedEvent(Id.Value, DateTimeOffset.UtcNow, name.Value));
    }

    /// <summary>
    /// Deletes a conference that never got off the ground: it must still be a draft and must not
    /// have received a single talk submission. Once speakers have been invited, the conference
    /// is part of their history and can no longer disappear.
    /// </summary>
    public void Delete()
    {
        if (IsDeleted)
        {
            throw new DomainException("Conference has already been deleted.");
        }

        if (Status != ConferenceStatus.Draft)
        {
            throw new DomainException(
                $"Conference cannot be deleted when status is '{Status}'. Only conferences in 'Draft' status can be deleted."
            );
        }

        if (_talks.Any())
        {
            throw new DomainException(
                "Conference cannot be deleted because talks have already been submitted."
            );
        }

        RaiseEvent(new ConferenceDeletedEvent(Id.Value, DateTimeOffset.UtcNow));
    }

    public void ChangeStatus(ConferenceStatus newStatus)
    {
        ValidateStatusTransition(Status, newStatus);

        RaiseEvent(
            new ConferenceStatusChangedEvent(Id.Value, DateTimeOffset.UtcNow, newStatus.ToString())
        );
    }

    private void ValidateStatusTransition(
        ConferenceStatus currentStatus,
        ConferenceStatus newStatus
    )
    {
        // Forward transitions (or no change)
        if (newStatus >= currentStatus)
        {
            // No change is always allowed
            if (currentStatus == newStatus)
            {
                return;
            }

            // A conference can be created with just a name, but it must be fully described
            // before it leaves Draft.
            if (currentStatus == ConferenceStatus.Draft && !HasCompleteDetails())
            {
                throw new DomainException(
                    $"Conference cannot be changed to '{newStatus}' status without dates, venue and a complete address. Please complete the conference details first."
                );
            }

            // Draft -> CallForSpeakers requires talk types
            if (
                currentStatus == ConferenceStatus.Draft
                && newStatus == ConferenceStatus.CallForSpeakers
            )
            {
                if (!_talkTypes.Any())
                {
                    throw new DomainException(
                        "Conference cannot be changed to 'CallForSpeakers' status without defined talk types. Please define at least one talk type first."
                    );
                }
            }

            // Any status -> ProgramPublished requires accepted talks with room and slot
            if (newStatus == ConferenceStatus.ProgramPublished)
            {
                var acceptedTalks = _talks.Where(t => t.Status == TalkStatus.Accepted).ToList();

                if (!acceptedTalks.Any())
                {
                    throw new DomainException(
                        "Conference cannot be changed to 'ProgramPublished' status without at least one accepted talk."
                    );
                }

                var unscheduledTalks = acceptedTalks
                    .Where(t => t.Slot == null || t.Room == null)
                    .ToList();

                if (unscheduledTalks.Any())
                {
                    throw new DomainException(
                        $"Conference cannot be changed to 'ProgramPublished' status. All accepted talks must have a room and time slot assigned. {unscheduledTalks.Count} talk(s) are not fully scheduled."
                    );
                }
            }
        }
        // Backward transitions (rollback)
        else
        {
            // ProgramPublished cannot be rolled back
            if (currentStatus == ConferenceStatus.ProgramPublished)
            {
                throw new DomainException(
                    "Conference status cannot be changed back from 'ProgramPublished'. The program has been published and cannot be unpublished."
                );
            }

            // Rollbacks go one step at a time
            if (newStatus != currentStatus - 1)
            {
                throw new DomainException(
                    $"Conference status cannot be changed back from '{currentStatus}' to '{newStatus}'. Go back one step at a time."
                );
            }

            // CallForSpeakers -> Draft only if no talks submitted
            if (newStatus == ConferenceStatus.Draft && _talks.Any())
            {
                throw new DomainException(
                    "Conference status cannot be changed back to 'Draft' when talks have already been submitted. Consider closing the Call for Speakers instead."
                );
            }
        }
    }

    /// <summary>
    /// Replaces the details as a whole. Possible until the program is published, so a typo can still
    /// be corrected after the call for speakers was opened or closed. A start or deadline that lies
    /// in the past is only refused when it is being changed: a conference whose date has since
    /// passed can still be corrected in its other details. Other changes follow from what the
    /// conference has become: once the call for speakers was opened, dates, venue and address must
    /// stay complete, and moved dates must still contain every time slot and scheduled talk.
    /// </summary>
    /// <param name="now">The moment the change is made, which dates and the deadline are judged by.</param>
    public void UpdateDetails(
        Text name,
        Time? conferenceTime,
        Location location,
        DateTimeOffset now,
        Text? description = null,
        Website? website = null,
        Text? speakerNotes = null,
        DateTimeOffset? submissionDeadline = null
    )
    {
        EnsureDetailsAreEditable();

        if (Status != ConferenceStatus.Draft)
        {
            EnsureDetailsStayComplete(conferenceTime, location);
        }

        if (conferenceTime != ConferenceTime)
        {
            EnsureStartIsNotInThePast(conferenceTime, now);
            EnsureScheduleFitsConferenceDays(conferenceTime);
        }

        if (submissionDeadline != SubmissionDeadline)
        {
            EnsureDeadlineIsNotInThePast(submissionDeadline, now);
        }

        EnsureDeadlineIsNotAfterStart(submissionDeadline, conferenceTime);

        RaiseEvent(
            new ConferenceDetailsUpdatedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                name.Value,
                conferenceTime?.Start,
                conferenceTime?.End,
                location.Name?.Value,
                location.Address.Street,
                location.Address.City,
                location.Address.State,
                location.Address.PostalCode,
                location.Address.Country,
                description?.Value,
                website?.Value,
                speakerNotes?.Value,
                submissionDeadline
            )
        );
    }

    // A conference is on a calendar day, not at a moment: starting today is fine, whatever time of
    // day the start is given as. Days are UTC calendar days, like everywhere else in this aggregate.
    private static void EnsureStartIsNotInThePast(Time? conferenceTime, DateTimeOffset now)
    {
        if (conferenceTime is { } time && DayOf(time.Start) < DayOf(now))
        {
            throw new ArgumentException(
                "The conference must not start in the past.",
                nameof(conferenceTime)
            );
        }
    }

    private static void EnsureDeadlineIsNotInThePast(
        DateTimeOffset? submissionDeadline,
        DateTimeOffset now
    )
    {
        if (submissionDeadline < now)
        {
            throw new ArgumentException(
                "The submission deadline must not be in the past.",
                nameof(submissionDeadline)
            );
        }
    }

    private static void EnsureDeadlineIsNotAfterStart(
        DateTimeOffset? submissionDeadline,
        Time? conferenceTime
    )
    {
        if (submissionDeadline > conferenceTime?.Start)
        {
            throw new ArgumentException(
                "The submission deadline must not be after the start of the conference.",
                nameof(submissionDeadline)
            );
        }
    }

    public bool IsAcceptingTalkSubmissions() => Status == ConferenceStatus.CallForSpeakers;

    /// <summary>
    /// Takes a talk into review, or turns the submission away with a reason. Both outcomes are
    /// recorded: a speaker who submitted a talk is always told what became of it. A submission
    /// that arrives after the submission deadline is turned away, also while the call for speakers
    /// is still open; the call itself is only closed by the organizer. Each submission is answered
    /// once: hearing of it again changes nothing, even if the answer would be another one by now.
    /// </summary>
    /// <param name="submittedAt">When the speaker submitted the talk, as the deadline is judged by that moment and not by the moment the conference gets round to processing it.</param>
    public void SubmitTalk(
        TalkId talkId,
        TalkTypeId talkTypeId,
        DateTimeOffset submittedAt,
        SubmissionVersion submission
    )
    {
        // A talk whose submission is unknown was registered before submissions were told apart, so
        // this can only be that submission again.
        if (
            _answeredSubmissions.Contains((talkId, submission))
            || _talks.Any(t => t.Id == talkId && t.Submission is null)
        )
        {
            return;
        }

        if (!IsAcceptingTalkSubmissions())
        {
            RejectSubmission(
                talkId,
                submission,
                $"Conference is not accepting talk submissions. Current status: {Status}.",
                SubmissionRejectionReason.NotAcceptingSubmissions
            );
            return;
        }

        if (SubmissionDeadline is { } deadline && submittedAt > deadline)
        {
            RejectSubmission(
                talkId,
                submission,
                $"The deadline for talk submissions ended at {deadline:O}.",
                SubmissionRejectionReason.SubmissionDeadlinePassed
            );
            return;
        }

        if (!_talkTypes.Any(tt => tt.Id == talkTypeId))
        {
            RejectSubmission(
                talkId,
                submission,
                $"Talk type '{talkTypeId.Value}' is not offered by this conference.",
                SubmissionRejectionReason.TalkTypeNotOffered
            );
            return;
        }

        if (_talks.Any(t => t.Id == talkId))
        {
            RejectSubmission(
                talkId,
                submission,
                "This talk has already been submitted to this conference.",
                SubmissionRejectionReason.AlreadySubmitted
            );
            return;
        }

        RaiseEvent(
            new TalkSubmissionRegisteredEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkId.Value,
                talkTypeId.Value,
                submission.Value
            )
        );
    }

    /// <summary>
    /// Whether the talk is in review because of this submission: not if the conference turned it
    /// away or has given the talk back since.
    /// </summary>
    public bool HoldsSubmission(TalkId talkId, SubmissionVersion submission) =>
        _talks.Any(t => t.Id == talkId && (t.Submission is null || t.Submission == submission));

    private void RejectSubmission(
        TalkId talkId,
        SubmissionVersion submission,
        string explanation,
        SubmissionRejectionReason reason
    ) =>
        RaiseEvent(
            new TalkSubmissionRejectedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkId.Value,
                explanation,
                reason.ToString(),
                submission.Value
            )
        );

    private void MarkAnswered(Guid talkId, long? submissionVersion)
    {
        if (submissionVersion is { } version)
        {
            _answeredSubmissions.Add(
                (new TalkId(new GuidV7(talkId)), new SubmissionVersion(version))
            );
        }
    }

    /// <summary>
    /// Answers a speaker's request for a submission back. An accepted talk stays, because it is part
    /// of the conference's plan (and, once published, of the program). Everything else is taken out,
    /// also a talk the conference never registered: it turned it away, so there is nothing to keep.
    /// Each request is answered once; a repeat changes nothing, even if the decision on the talk has
    /// changed since.
    /// </summary>
    public void WithdrawTalk(TalkId talkId, WithdrawalRequestId requestId)
    {
        if (_answeredWithdrawalRequests.Contains(requestId))
        {
            return;
        }

        if (_talks.Any(t => t.Id == talkId && t.Status == TalkStatus.Accepted))
        {
            RaiseEvent(
                new TalkWithdrawalRefusedEvent(
                    Id.Value,
                    DateTimeOffset.UtcNow,
                    talkId.Value,
                    requestId.Value
                )
            );
            return;
        }

        RaiseEvent(
            new TalkSubmissionWithdrawnEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkId.Value,
                requestId.Value
            )
        );
    }

    public void AcceptTalk(TalkId talkId)
    {
        EnsureProgramIsNotPublished();

        RaiseEvent(new TalkAcceptedEvent(Id.Value, DateTimeOffset.UtcNow, talkId.Value));
    }

    /// <summary>
    /// Rejects a talk, optionally with the organizer's reason (kept on the event for the
    /// projections). A later <see cref="AcceptTalk"/> takes the rejection back, and the reason with it.
    /// </summary>
    public void RejectTalk(TalkId talkId, DecisionReason? reason = null)
    {
        EnsureProgramIsNotPublished();

        RaiseEvent(
            new TalkRejectedEvent(Id.Value, DateTimeOffset.UtcNow, talkId.Value, reason?.Value)
        );
    }

    /// <summary>
    /// Puts a talk on the waiting list: neither accepted nor rejected yet. Like the other decisions
    /// it can be followed by another one (accept or reject) until the program is published. A
    /// waitlisted talk is not part of the program and cannot be planned.
    /// </summary>
    public void WaitlistTalk(TalkId talkId)
    {
        EnsureProgramIsNotPublished();

        RaiseEvent(new TalkWaitlistedEvent(Id.Value, DateTimeOffset.UtcNow, talkId.Value));
    }

    /// <summary>
    /// Records the organizer's internal assessment of a submission: a rating, a comment, or both.
    /// It replaces the previous assessment as a whole, so giving neither takes it back. It is the
    /// organizer's own working note, never shown to the speaker, and has no effect on the decision,
    /// so it stays possible after the program is published.
    /// </summary>
    public void ReviewTalk(TalkId talkId, ReviewRating? rating, ReviewComment? comment)
    {
        // Unknown talks are refused (NotPartOfConferenceException -> 404).
        FindTalk(talkId.Value);

        RaiseEvent(
            new TalkReviewedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkId.Value,
                rating?.Value,
                comment?.Value
            )
        );
    }

    /// <summary>
    /// Places an accepted talk in a time slot, optionally in a room as well. The slot must lie on
    /// the conference days, must not be shorter than the talk's talk type, and the room (the given
    /// one, else the one the talk already has) must be free at that time. Room and slot are
    /// validated together, so moving a talk to another slot and room in one go never collides with
    /// the position it is leaving.
    /// </summary>
    public void ScheduleTalk(TalkId talkId, Time slot, RoomId? roomId = null)
    {
        EnsureProgramIsNotPublished();

        var talk = FindTalk(talkId.Value);
        EnsureTalkCanBePlanned(talk);
        EnsureWithinConferenceDays(slot);

        var talkType = FindTalkType(talk.TalkTypeId.Value);
        if (slot.Duration < TimeSpan.FromMinutes(talkType.DurationInMinutes))
        {
            throw new DomainException(
                $"The slot is {slot.Duration.TotalMinutes:0} minutes long, but the talk type '{talkType.Name.Value}' needs {talkType.DurationInMinutes} minutes."
            );
        }

        var room = roomId is null ? talk.Room : FindRoom(roomId);
        if (room is not null)
        {
            EnsureRoomIsFree(talk, room, slot);
        }

        RaiseEvent(
            new TalkScheduledEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkId.Value,
                slot.Start,
                slot.End
            )
        );

        if (roomId is not null)
        {
            RaiseTalkAssignedToRoom(talkId, room!);
        }
    }

    /// <summary>
    /// Puts a scheduled talk into a room. The talk needs its time slot first, because a room is
    /// only free or taken for a given period.
    /// </summary>
    public void AssignTalkToRoom(TalkId talkId, RoomId roomId)
    {
        EnsureProgramIsNotPublished();

        var room = FindRoom(roomId);
        var talk = FindTalk(talkId.Value);
        EnsureTalkCanBePlanned(talk);

        if (talk.Slot is not { } slot)
        {
            throw new DomainException(
                "The talk has no time slot yet. Schedule the talk before assigning it to a room."
            );
        }

        EnsureRoomIsFree(talk, room, slot);

        RaiseTalkAssignedToRoom(talkId, room);
    }

    /// <summary>
    /// Takes a talk out of the schedule again: it loses its time slot and its room. Works for
    /// every talk that has a slot, also for one that was rejected after it had been scheduled.
    /// </summary>
    public void UnscheduleTalk(TalkId talkId)
    {
        EnsureProgramIsNotPublished();

        var talk = FindTalk(talkId.Value);

        if (talk.Slot is null)
        {
            throw new DomainException("The talk is not scheduled.");
        }

        RaiseEvent(new TalkUnscheduledEvent(Id.Value, DateTimeOffset.UtcNow, talkId.Value));
    }

    private void RaiseTalkAssignedToRoom(TalkId talkId, Room room) =>
        RaiseEvent(
            new TalkAssignedToRoomEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkId.Value,
                room.Id.Value,
                room.Name.Value
            )
        );

    private Room FindRoom(RoomId roomId) =>
        _rooms.FirstOrDefault(r => r.Id == roomId)
        ?? throw new NotPartOfConferenceException(
            $"Room with id '{roomId.Value}' does not exist for this conference."
        );

    private static void EnsureTalkCanBePlanned(Talk talk)
    {
        if (talk.Status != TalkStatus.Accepted)
        {
            throw new DomainException(
                $"Only accepted talks can be scheduled. The talk's status is '{talk.Status}'."
            );
        }
    }

    /// <summary>
    /// A room hosts one talk at a time. Only accepted talks occupy a room: a talk that was
    /// rejected after it had been scheduled does not block it.
    /// </summary>
    private void EnsureRoomIsFree(Talk talk, Room room, Time slot)
    {
        var isOccupied = _talks.Any(other =>
            other.Id != talk.Id
            && other.Status == TalkStatus.Accepted
            && other.Room?.Id == room.Id
            && other.Slot is { } otherSlot
            && otherSlot.Overlaps(slot)
        );

        if (isOccupied)
        {
            throw new DomainException(
                $"The room '{room.Name.Value}' is already taken by another talk at this time."
            );
        }
    }

    /// <summary>
    /// A period belongs to the conference when it starts and ends on the conference's days. Days
    /// are compared as UTC calendar days, the way the conference dates are stored.
    /// </summary>
    private void EnsureWithinConferenceDays(Time period)
    {
        if (ConferenceTime is not { } days)
        {
            throw new DomainException(
                "The conference has no dates yet. Set the conference dates first."
            );
        }

        if (!IsWithinDays(period, days))
        {
            throw new DomainException("The time must lie within the days of the conference.");
        }
    }

    private static bool IsWithinDays(Time period, Time days) =>
        DayOf(period.Start) >= DayOf(days.Start) && DayOf(period.End) <= DayOf(days.End);

    /// <summary>
    /// Moving the conference must not leave a time slot or a scheduled talk outside its days: the
    /// slots and the schedule would no longer belong to the conference. Without any days left (the
    /// dates are removed), nothing may be planned.
    /// </summary>
    private void EnsureScheduleFitsConferenceDays(Time? newDays)
    {
        var plannedPeriods = _timeSlots
            .Select(s => s.Period)
            .Concat(_talks.Where(t => t.Slot is not null).Select(t => t.Slot!));

        if (plannedPeriods.Any(period => newDays is null || !IsWithinDays(period, newDays)))
        {
            throw new DomainException(
                "The conference cannot take these dates: time slots or scheduled talks lie outside them. Remove the time slots and unschedule the talks first, or move them."
            );
        }
    }

    private void EnsureDetailsStayComplete(Time? conferenceTime, Location location)
    {
        // A conference that left the draft before the details became mandatory may be incomplete;
        // it is free to complete them, and nothing is taken away from it.
        if (HasCompleteDetails() && !AreComplete(conferenceTime, location))
        {
            throw new DomainException(
                "Dates, venue and a complete address cannot be removed once the call for speakers has been opened."
            );
        }
    }

    private static DateTimeOffset DayOf(DateTimeOffset moment)
    {
        var utc = moment.ToUniversalTime();
        return utc - utc.TimeOfDay;
    }

    public void AddRoom(RoomId roomId, Text name, int? capacity = null)
    {
        EnsureCapacityIsPlausible(capacity);

        if (_rooms.Any(r => r.Name.Value.Equals(name.Value, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                $"A room with the name '{name.Value}' already exists for this conference."
            );
        }

        RaiseEvent(
            new RoomAddedEvent(Id.Value, DateTimeOffset.UtcNow, roomId.Value, name.Value, capacity)
        );
    }

    /// <summary>
    /// Replaces name and capacity of a room as a whole; no capacity means "not stated". A room that
    /// scheduled talks sit in keeps its name (the schedule and the speakers' views carry the name
    /// the talk was put into the room under), but its capacity can still be changed. Once the
    /// program is published the rooms are locked like the rest of it.
    /// </summary>
    public void UpdateRoom(RoomId roomId, Text name, int? capacity)
    {
        EnsureCapacityIsPlausible(capacity);

        var room = FindRoom(roomId);
        EnsureProgramIsNotPublished("Rooms can no longer be edited.");

        if (room.Name.Value != name.Value)
        {
            if (
                _rooms.Any(r =>
                    r.Id != roomId
                    && r.Name.Value.Equals(name.Value, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                throw new DomainException(
                    $"A room with the name '{name.Value}' already exists for this conference."
                );
            }

            if (IsRoomInUse(roomId))
            {
                throw new DomainException(
                    $"The room '{room.Name.Value}' is used by scheduled talks and cannot be renamed. Take the talks out of the schedule first, or change only its capacity."
                );
            }
        }

        RaiseEvent(
            new RoomUpdatedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                roomId.Value,
                name.Value,
                capacity
            )
        );
    }

    /// <summary>
    /// Removes a room that no talk uses. A talk that was scheduled into the room keeps it until it
    /// is taken out of the schedule, so a room in use cannot disappear from under the program.
    /// </summary>
    public void RemoveRoom(RoomId roomId)
    {
        var room = _rooms.FirstOrDefault(r => r.Id == roomId)
            ?? throw new NotPartOfConferenceException(
                $"Room with id '{roomId.Value}' does not exist for this conference."
            );

        if (IsRoomInUse(roomId))
        {
            throw new DomainException(
                $"The room '{room.Name.Value}' is used by scheduled talks and cannot be removed. Take the talks out of the schedule first."
            );
        }

        RaiseEvent(new RoomRemovedEvent(Id.Value, DateTimeOffset.UtcNow, roomId.Value));
    }

    private bool IsRoomInUse(RoomId roomId) => _talks.Any(t => t.Room?.Id == roomId);

    private static void EnsureCapacityIsPlausible(int? capacity)
    {
        if (capacity is < Room.MinCapacity or > Room.MaxCapacity)
        {
            throw new ArgumentException(
                $"The capacity must be between {Room.MinCapacity} and {Room.MaxCapacity} people.",
                nameof(capacity)
            );
        }
    }

    public void AddTimeSlot(TimeSlotId timeSlotId, Time period)
    {
        if (period.End <= period.Start)
        {
            throw new DomainException("A time slot must end after it starts.");
        }

        EnsureWithinConferenceDays(period);

        if (_timeSlots.Any(s => s.Period == period))
        {
            throw new DomainException("A time slot with this start and end already exists.");
        }

        RaiseEvent(
            new TimeSlotAddedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                timeSlotId.Value,
                period.Start,
                period.End
            )
        );
    }

    public void RemoveTimeSlot(TimeSlotId timeSlotId)
    {
        var timeSlot = _timeSlots.FirstOrDefault(s => s.Id == timeSlotId)
            ?? throw new NotPartOfConferenceException(
                $"Time slot with id '{timeSlotId.Value}' does not exist for this conference."
            );

        if (_talks.Any(t => t.Slot == timeSlot.Period))
        {
            throw new DomainException(
                "A time slot with scheduled talks cannot be removed. Move the talks to another time slot first."
            );
        }

        RaiseEvent(new TimeSlotRemovedEvent(Id.Value, DateTimeOffset.UtcNow, timeSlotId.Value));
    }

    public void DefineTalkType(TalkTypeId talkTypeId, Text name, int durationInMinutes)
    {
        EnsureDurationIsPlausible(durationInMinutes);
        EnsureIsEditable();

        if (
            _talkTypes.Any(tt =>
                tt.Name.Value.Equals(name.Value, StringComparison.OrdinalIgnoreCase)
            )
        )
        {
            throw new DomainException(
                $"A talk type with the name '{name.Value}' already exists for this conference."
            );
        }

        RaiseEvent(
            new TalkTypeDefinedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkTypeId.Value,
                name.Value,
                durationInMinutes
            )
        );
    }

    /// <summary>
    /// Replaces name and duration of a talk type. Like defining and removing, only while the
    /// conference is a draft. A talk that is already in a slot must still fit: the new duration
    /// must not exceed the slot of any talk of this type.
    /// </summary>
    public void UpdateTalkType(TalkTypeId talkTypeId, Text name, int durationInMinutes)
    {
        EnsureDurationIsPlausible(durationInMinutes);
        EnsureIsEditable();

        var talkType = FindExistingTalkType(talkTypeId);

        if (
            _talkTypes.Any(tt =>
                tt.Id != talkTypeId
                && tt.Name.Value.Equals(name.Value, StringComparison.OrdinalIgnoreCase)
            )
        )
        {
            throw new DomainException(
                $"A talk type with the name '{name.Value}' already exists for this conference."
            );
        }

        var newDuration = TimeSpan.FromMinutes(durationInMinutes);
        if (
            _talks.Any(t =>
                t.TalkTypeId == talkTypeId && t.Slot is { } slot && slot.Duration < newDuration
            )
        )
        {
            throw new DomainException(
                $"The talk type '{talkType.Name.Value}' cannot last {durationInMinutes} minutes: talks of this type are scheduled in shorter slots."
            );
        }

        RaiseEvent(
            new TalkTypeUpdatedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                talkTypeId.Value,
                name.Value,
                durationInMinutes
            )
        );
    }

    /// <summary>
    /// Removes a talk type no talk was submitted in. Talk types can only be removed while the
    /// conference is a draft, which cannot have submissions; the check keeps a talk type from
    /// disappearing from under a submission should that ever change.
    /// </summary>
    public void RemoveTalkType(TalkTypeId talkTypeId)
    {
        EnsureIsEditable();

        var talkType = FindExistingTalkType(talkTypeId);

        if (_talks.Any(t => t.TalkTypeId == talkTypeId))
        {
            throw new DomainException(
                $"The talk type '{talkType.Name.Value}' is used by submitted talks and cannot be removed."
            );
        }

        RaiseEvent(new TalkTypeRemovedEvent(Id.Value, DateTimeOffset.UtcNow, talkTypeId.Value));
    }

    private TalkType FindExistingTalkType(TalkTypeId talkTypeId) =>
        _talkTypes.FirstOrDefault(tt => tt.Id == talkTypeId)
        ?? throw new NotPartOfConferenceException(
            $"Talk type with id '{talkTypeId.Value}' does not exist for this conference."
        );

    private static void EnsureDurationIsPlausible(int durationInMinutes)
    {
        if (durationInMinutes is < TalkType.MinDurationInMinutes or > TalkType.MaxDurationInMinutes)
        {
            throw new ArgumentException(
                $"The duration must be between {TalkType.MinDurationInMinutes} and {TalkType.MaxDurationInMinutes} minutes.",
                nameof(durationInMinutes)
            );
        }
    }

    protected override void ApplyEvent(IDomainEvent @event)
    {
        switch (@event)
        {
            case ConferenceCreatedEvent e:
                Id = new ConferenceId(new GuidV7(e.AggregateId));
                Name = new Text(e.Name);
                ConferenceTime = ToTime(e.Start, e.End);
                Location = new Location(
                    e.LocationName is null ? null : new Text(e.LocationName),
                    new Address(e.Street, e.City, e.State, e.PostalCode, e.Country)
                );
                OrganizerId = new OrganizerId(new GuidV7(e.OrganizerId));
                Status = Enum.Parse<ConferenceStatus>(e.Status);
                ApplyCallDetails(e.Description, e.Website, e.SpeakerNotes, e.SubmissionDeadline);
                break;
            case ConferenceRenamedEvent e:
                Name = new Text(e.Name);
                break;
            case ConferenceStatusChangedEvent e:
                Status = Enum.Parse<ConferenceStatus>(e.Status);
                break;
            case ConferenceDeletedEvent:
                IsDeleted = true;
                break;
            case ConferenceDetailsUpdatedEvent e:
                Name = new Text(e.Name);
                ConferenceTime = ToTime(e.Start, e.End);
                Location = new Location(
                    e.LocationName is null ? null : new Text(e.LocationName),
                    new Address(e.Street, e.City, e.State, e.PostalCode, e.Country)
                );
                ApplyCallDetails(e.Description, e.Website, e.SpeakerNotes, e.SubmissionDeadline);
                break;
            case TalkSubmissionRegisteredEvent e:
                _talks.Add(
                    new Talk(
                        new TalkId(new GuidV7(e.TalkId)),
                        new TalkTypeId(new GuidV7(e.TalkTypeId)),
                        e.SubmissionVersion is { } registered
                            ? new SubmissionVersion(registered)
                            : null
                    )
                );
                MarkAnswered(e.TalkId, e.SubmissionVersion);
                break;
            case TalkSubmissionRejectedEvent e:
                MarkAnswered(e.TalkId, e.SubmissionVersion);
                break;
            case TalkSubmissionWithdrawnEvent e:
                _talks.RemoveAll(t => t.Id.Value == (GuidV7)e.TalkId);
                if (e.RequestId is { } answered)
                {
                    _answeredWithdrawalRequests.Add(new WithdrawalRequestId(new GuidV7(answered)));
                }
                break;
            case TalkWithdrawalRefusedEvent e:
                _answeredWithdrawalRequests.Add(new WithdrawalRequestId(new GuidV7(e.RequestId)));
                break;
            case TalkAcceptedEvent e:
                FindTalk(e.TalkId).Accept();
                break;
            case TalkRejectedEvent e:
                FindTalk(e.TalkId).Reject();
                break;
            case TalkWaitlistedEvent e:
                FindTalk(e.TalkId).Waitlist();
                break;
            case TalkScheduledEvent e:
                FindTalk(e.TalkId).Schedule(new Time(e.TalkStart, e.TalkEnd));
                break;
            case TalkAssignedToRoomEvent e:
                FindTalk(e.TalkId)
                    .AssignRoom(new RoomId(new GuidV7(e.RoomId)), new Text(e.RoomName));
                break;
            case TalkUnscheduledEvent e:
                FindTalk(e.TalkId).Unschedule();
                break;
            case RoomAddedEvent e:
                _rooms.Add(
                    new Room(new RoomId(new GuidV7(e.RoomId)), new Text(e.RoomName), e.Capacity)
                );
                break;
            case RoomUpdatedEvent e:
                var roomToUpdate = _rooms.First(r => r.Id.Value == (GuidV7)e.RoomId);
                roomToUpdate.Name = new Text(e.RoomName);
                roomToUpdate.Capacity = e.Capacity;
                break;
            case RoomRemovedEvent e:
                var roomToRemove = _rooms.First(r => r.Id.Value == (GuidV7)e.RoomId);
                _rooms.Remove(roomToRemove);
                break;
            case TimeSlotAddedEvent e:
                _timeSlots.Add(
                    new TimeSlot(
                        new TimeSlotId(new GuidV7(e.TimeSlotId)),
                        new Time(e.SlotStart, e.SlotEnd)
                    )
                );
                break;
            case TimeSlotRemovedEvent e:
                _timeSlots.RemoveAll(s => s.Id.Value == (GuidV7)e.TimeSlotId);
                break;
            case TalkTypeDefinedEvent e:
                _talkTypes.Add(
                    new TalkType(
                        new TalkTypeId(new GuidV7(e.TalkTypeId)),
                        new Text(e.TalkTypeName),
                        e.TalkTypeDurationInMinutes
                    )
                );
                break;
            case TalkTypeUpdatedEvent e:
                var talkTypeToUpdate = FindTalkType(e.TalkTypeId);
                _talkTypes[_talkTypes.IndexOf(talkTypeToUpdate)] = new TalkType(
                    talkTypeToUpdate.Id,
                    new Text(e.TalkTypeName),
                    e.TalkTypeDurationInMinutes
                );
                break;
            case TalkTypeRemovedEvent e:
                var talkTypeToRemove = FindTalkType(e.TalkTypeId);
                _talkTypes.Remove(talkTypeToRemove);
                break;
        }
    }

    private void ApplyCallDetails(
        string? description,
        string? website,
        string? speakerNotes,
        DateTimeOffset? submissionDeadline
    )
    {
        Description = description is null ? null : new Text(description);
        Website = website is null ? null : new Website(website);
        SpeakerNotes = speakerNotes is null ? null : new Text(speakerNotes);
        SubmissionDeadline = submissionDeadline;
    }

    private bool HasCompleteDetails() => AreComplete(ConferenceTime, Location);

    private static bool AreComplete(Time? conferenceTime, Location location) =>
        conferenceTime is not null
        && location.Name is not null
        && location.Address.Street is not null
        && location.Address.City is not null
        && location.Address.State is not null
        && location.Address.PostalCode is not null
        && location.Address.Country is not null;

    private static Time? ToTime(DateTimeOffset? start, DateTimeOffset? end) =>
        start is { } s && end is { } e ? new Time(s, e) : null;

    /// <summary>
    /// Once the program is published, visitors rely on it. Decisions on talks and changes to the
    /// schedule would make it differ from what was published, and publishing cannot be undone, so
    /// they are refused for good.
    /// </summary>
    private void EnsureProgramIsNotPublished() =>
        EnsureProgramIsNotPublished(
            "Talks can no longer be accepted, rejected, put on the waiting list, scheduled or taken out of the schedule."
        );

    private void EnsureProgramIsNotPublished(string consequence)
    {
        if (Status == ConferenceStatus.ProgramPublished)
        {
            throw new DomainException(
                $"The program has been published and can no longer be changed. {consequence}"
            );
        }
    }

    /// <summary>
    /// Name, dates, venue and the call details stay correctable until the program is published:
    /// from then on visitors rely on them, as on the rest of the program.
    /// </summary>
    private void EnsureDetailsAreEditable()
    {
        if (Status == ConferenceStatus.ProgramPublished)
        {
            throw new DomainException(
                $"Conference cannot be edited when status is '{Status}'. The program has been published and the details can no longer be changed."
            );
        }
    }

    private void EnsureIsEditable()
    {
        if (Status >= ConferenceStatus.CallForSpeakers)
        {
            throw new DomainException(
                $"Conference cannot be edited when status is '{Status}'. Only conferences in 'Draft' status can be edited."
            );
        }
    }

    private Talk FindTalk(Guid talkId) =>
        _talks.FirstOrDefault(s => s.Id.Value == (GuidV7)talkId)
        ?? throw new NotPartOfConferenceException(
            $"Talk '{talkId}' is not part of this conference."
        );

    private TalkType FindTalkType(Guid talkTypeId) =>
        _talkTypes.First(tt => tt.Id.Value == (GuidV7)talkTypeId);
}
