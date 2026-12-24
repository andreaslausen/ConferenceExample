# Backend Architecture

Clean Architecture with Domain-Driven Design. Solution: `src/backend/ConferenceExample.sln`.

## Bounded contexts

Three bounded contexts are implemented today, each with its own layered stack:

- **Speaker** — speaker profiles (name, biography, optional company, website and up to 3 further links). A profile has its own `SpeakerId`,
  deliberately distinct from the account's `UserId`, so one account can hold several role
  profiles later on.
- **Talk** — a speaker's talks, independent of any conference: created, edited, deleted, and
  submitted to conferences. The `Talk` aggregate also records each submission it made. A talk
  has exactly one owner (`SpeakerId`) and up to 3 co-speakers, who have to agree to an invitation (see below).
  Optional details: language (`German`/`English`), level (`Beginner`/`Intermediate`/`Expert`) and notes for the organizer.
- **Conference** — conferences, talk types, rooms, schedules, and the program. Receives talk
  submissions, decides on them, schedules accepted talks.

The arc42 docs (`src/documentation/chapters/04_solution_strategy.adoc`,
`05_building_block_view.adoc`) describe further planned bounded contexts (Voting,
Notification, Attendee, Content) that don't exist in code yet — check there before assuming
a subdomain has no home.

### How a submission works

This is the one flow that crosses all three contexts, so it's worth knowing before touching
any of them. See ADR-5 in `src/documentation/chapters/09_architecture_decisions.adoc` for the
rationale.

1. A speaker submits an existing talk: `Talk.SubmitToConference(conferenceId, talkTypeId)`
   raises `TalkSubmittedToConferenceEvent` on the **talk's own** stream, carrying the talk's
   title, abstract, tags and optional language, level and organizer notes as a **snapshot**, plus the talk's `CoSpeakerIds` at that moment
   (speakers who only have an open invitation are not co-speakers yet and are not part of it).
2. The Conference BC handles that event (`Conference.Persistence`'s `TalkSubmittedToConferenceEventHandler`) and
   calls `Conference.SubmitTalk(talkId, talkTypeId)`, which either raises
   `TalkSubmissionRegisteredEvent` or turns the submission away with
   `TalkSubmissionRejectedEvent` (unknown conference, not accepting submissions, talk type not
   offered, already submitted). On registration it writes a `ConferenceTalkDocument` combining
   the event's snapshot with name, biography, company and links of everyone involved (owner and co-speakers)
   from its own speaker projection. Company, links and the organizer notes are shown to organizers only; the public program gets language and level.
3. The Talk BC projects the outcome back into its submission read model
   (`TalkSubmissionRegistered`/`TalkAccepted`/`TalkRejected`/`TalkWaitlisted`/`TalkSubmissionRejected` event handlers),
   so the speaker sees `Pending` → `Submitted` → `Accepted` /
   `Rejected` / `Waitlisted`, or `Failed` with a reason. A rejection may carry the organizer's optional reason (`DecisionReason`, at most 1000 characters, 400 beyond that;
   `TalkRejectedEvent.Reason`), which both contexts project onto their submission documents (`decisionReason`, shown to the organizer and
   to the speaker) and which an acceptance afterwards clears; it is separate from the technical `Reason`/`ReasonCode` of `Failed`. It also projects the Conference BC's scheduling events
   (`TalkScheduledEvent`, `TalkAssignedToRoomEvent`, `TalkUnscheduledEvent`) onto the submission (time slot and room name,
   version-guarded in `TalkSubmissionScheduleUpdater`), so the speaker sees when and where an
   accepted talk takes place.

A conference that is known to be past its call for speakers is refused earlier: `SubmitTalkToConferenceCommandHandler` asks
`ISubmissionWindowReplica` (see below) and returns `Error.Conflict` (409) before any event is raised, so the speaker
hears it from the request. That replica only answers "known to be closed" (status `CallForSpeakersClosed`, a
published program, or a submission deadline that has passed at the moment the handler reads from its `TimeProvider`); an
unknown or still-draft conference is left to the Conference aggregate, so a replica that lags
a moment behind never refuses a valid submission. The aggregate stays the authority and still rejects asynchronously;
it also judges the optional `SubmissionDeadline` (`SubmitTalk(talkId, talkTypeId, submittedAt)` is given the moment the speaker submitted,
the Talk event's `OccurredAt`, not the moment the Conference BC gets to it; a submission after the deadline is rejected with
`SubmissionDeadlinePassed` even though the call is still open, because only the organizer closes the call). Its `TalkSubmissionRejectedEvent` carries a machine-readable `ReasonCode` (`SubmissionRejectionReason`) next to the English
`Reason`, which the Talk BC stores and exposes (`GetTalkSubmissionsDto.ReasonCode`) so the UI can show its own German text.

**The waiting list and the internal review.** Besides accepting and rejecting, the organizer can put a submission on the waiting list
(`PUT .../talks/{talkId}/waitlist`, `Conference.WaitlistTalk`, `TalkWaitlistedEvent`; `TalkStatus.Waitlisted` / `SubmissionStatus.Waitlisted`).
It is a third decision like the other two: the same lock after the program is published, the organizer may change it into an acceptance or
a rejection (and back), the Talk BC projects it through its own `TalkWaitlistedEventHandler` and the shared `TalkSubmissionStatusUpdater`
(a decision, so it is version-guarded, stamps `DecisionChangedAt` for the speaker's news, and clears a `decisionReason`), and the speaker can still
withdraw it. Everything that evaluates the status treats it like a rejected talk except for the label: only `Accepted` talks belong in the program,
can be planned, occupy a room, count towards publishing or make a submission non-withdrawable. The organizer's rating (1 to 5 stars, `ReviewRating`) and
comment (at most 2000 characters, `ReviewComment`) are one `TalkReviewedEvent` that replaces the previous review as a whole
(`PUT .../talks/{talkId}/review`, `Conference.ReviewTalk`; neither rating nor comment takes it back). The aggregate keeps no state for it and does not lock it
after publication. Only the Conference BC's `conference_talk_readmodels` document (`rating`, `reviewComment`) and `GET .../talks` (organizer only, filterable
by `status` and `minRating` and sortable with `sort=rating`, evaluated in the database query before paging via `ConferenceTalkFilter`) know it; it is never projected into
the Talk BC, the program or the schedule.

**Withdrawing a submission** is a request the conference answers, like submitting, because only the Conference aggregate knows for
sure whether the talk has been accepted (see ADR-8). The owner asks with `DELETE /api/talks/{id}/submissions/{conferenceId}` (`202`):

1. `WithdrawTalkSubmissionCommandHandler` asks `ISubmissionOutcomeReplica` (a `*Replica`: command handlers must not read read models)
   and refuses (409) a submission known to be `Accepted` and one that is still `Pending` (the conference has not confirmed receipt).
   The replica lags, so it is only a hint. Otherwise `Talk.RequestWithdrawal` raises `TalkWithdrawalRequestedEvent` with a fresh
   `RequestId`. The talk **keeps** the submission (so it cannot be submitted there again yet); the read model shows
   `withdrawalRequested`, the status stays what the conference last said. Asking again while unanswered raises nothing.
2. The Conference BC (`TalkWithdrawalRequestedEventHandler` → `ConferenceTalkWithdrawal`) calls `Conference.WithdrawTalk(talkId,
   requestId)`. An **accepted** talk stays, published or not (`TalkWithdrawalRefusedEvent`). Anything else — also a talk the conference
   never registered — is given back (`TalkSubmissionWithdrawnEvent`), and the `ConferenceTalkDocument` is deleted. For a conference
   that does not exist the confirmation is queued in the outbox without a stream, like the refusal of a submission.
3. The Talk BC tells the talk itself (`TalkSubmissionWithdrawnEventHandler` / `TalkWithdrawalRefusedEventHandler` →
   `TalkWithdrawalAnswer`): `ConfirmWithdrawal` raises `TalkWithdrawnFromConferenceEvent` and forgets the submission,
   `KeepSubmission` raises `TalkSubmissionKeptEvent`, after which the speaker may ask again.

Each request is answered once: the Conference aggregate remembers answered request ids and the Talk aggregate only takes the answer to
its outstanding request, so a redelivery never takes back a later submission. The Talk BC's projection keeps a withdrawn submission
document as a `withdrawn` marker (not listed any more) so Conference events still on their way for that submission are dropped instead
of retried as "not projected yet"; a new submission to the same conference replaces the marker. The Conference BC does the same on its
side: when `ConferenceTalkDocumentUpdater` finds no document for a talk, it checks the aggregate and drops the update if the talk is
no longer part of the conference (instead of retrying for ever). A `TalkWithdrawnFromConferenceEvent` **without** `RequestId` is from
before the request existed; the Conference BC still subscribes to it and treats it as the request, in case one is undelivered.

**Snapshots don't resync.** Editing a talk or a speaker profile — or adding/removing
co-speakers — afterwards affects *future* submissions only. The Conference BC deliberately does **not** subscribe to Talk's edit events
— a conference reviews and publishes what was actually submitted. Don't "fix" this by adding
those subscriptions.

**Deleting a talk** removes it from the speaker's list only; conferences keep the submissions
they already registered.

### Conference master data and the submission deadline

Besides name, dates and location, the Conference aggregate carries four optional details: `Description`, `Website` (a `Website` value
object: absolute http/https URL, else `ArgumentException` → 400), `SpeakerNotes` and `SubmissionDeadline`. They travel in
`ConferenceCreatedEvent`/`ConferenceDetailsUpdatedEvent` (new, nullable parameters with a default, so older events read as "none"),
are replaced as a whole by `UpdateDetails`. Like `Rename` they stay editable until the program is published (`EnsureDetailsAreEditable`, 409 afterwards), not only in `Draft`; talk types follow their own rule (see "Editing rooms and talk types"). Once the call has been opened, `UpdateDetails` refuses to take dates, venue or address away from a complete conference, and moving the dates is refused (409) while a time slot or a scheduled talk would lie outside them. The Talk BC's conference replica and the conference read model follow `ConferenceRenamedEvent`/`ConferenceDetailsUpdatedEvent`.
`GET /api/Conferences?acceptingSubmissions=true` lists only conferences in `CallForSpeakers` whose deadline has not passed
(`IConferenceReadModelRepository.GetAll(..., openForSubmissionsAt)`, evaluated in the database query before paging).

### Input validation

Input that makes no sense is refused with 400 (an `ArgumentException`, mapped by `ValidationExceptionHandler`, from the value
objects and from the aggregate method that takes the value); a request that contradicts existing state is 409 (`DomainException`,
or a `Result` with `Error.Conflict`). The rules: a talk type lasts 1 to 720 minutes (`TalkType.MinDurationInMinutes` /
`MaxDurationInMinutes`); a talk title is not blank (checked in `Talk.Create`/`EditTitle`, *not* in the `TalkTitle` constructor, because events
replay through it and an old title must still load); a conference does not start before today and its submission deadline is
neither past nor after the start (`Conference.Create`/`UpdateDetails` are given "now" by the handler from `TimeProvider`; calendar days are UTC;
`UpdateDetails` judges a start or deadline only when it changes, so a conference whose date has passed can still be corrected). Checks that
must not run on replay belong in the command methods, never in `ApplyEvent`.

A conference name is unique per organizer (case-insensitive, trimmed). The aggregate cannot see its siblings, so `CreateConference`,
`RenameConference` and `UpdateConferenceDetails` handlers ask `IConferenceNameLookup` (a `*Lookup` on the conference read model,
see "Three interfaces, one projection") and answer `Error.Conflict` (409). It lags the event store by the outbox delivery time, so
two simultaneous requests can both pass. Registration is checked by `RegistrationRules` in `ConferenceExample.Authentication` (email format;
password of 8 to 128 characters with a letter and a digit; 400 with the usual `ErrorResponseDto`). The frontend repeats the simple rules in
`src/shared/lib/validation.ts`; keep the two in step.

### Planning rules

The Conference aggregate guards the schedule (`ScheduleTalk`, `AssignTalkToRoom`, `AddTimeSlot`;
violations are `DomainException`s → 409): only accepted talks are planned, a room hosts one accepted
talk at a time (overlapping periods collide, touching ones don't), a room needs a time first, times
and time slots must lie on the conference days (compared as UTC calendar days), and a slot must not
be shorter than its talk type. `ScheduleTalk` takes an optional room so a move to another time *and*
room is validated as one final position; don't replace that with two separate calls in clients.
`UnscheduleTalk` takes any talk that has a slot (also a rejected one) out of the schedule again; one
`TalkUnscheduledEvent` clears slot and room (`DELETE .../talks/{talkId}/schedule`, 409 without a slot).

### The published program is locked

Once the conference status is `ProgramPublished` (which can't be undone), the Conference aggregate refuses
`AcceptTalk`, `RejectTalk`, `WaitlistTalk`, `ScheduleTalk`, `AssignTalkToRoom` and `UnscheduleTalk` with a `DomainException` (409),
so the program can't drift from what was published. `RemoveRoom` refuses (409) any room a talk of the conference
still has, regardless of status. There is no way to unpublish; that is deliberate.

The Talk BC deliberately has no matching lock: a talk belongs to its speaker and is reused across conferences, so
editing or deleting it must stay possible even while one conference has it in a published program (the speaker may be
reworking it for the next one). That is safe because a submission is a snapshot (`TalkSubmittedToConferenceEvent`) and the
conference's program shows that snapshot, not the live talk. Don't add a check that ties `EditTalk`/`DeleteTalk` to a
conference's state.

### Editing rooms and talk types

`UpdateRoom` and `UpdateTalkType` replace name and capacity (rooms, optional, `Room.MinCapacity`..`MaxCapacity` = 1..10 000, else
`ArgumentException` → 400) respectively name and duration (talk types, 1 to 720 minutes) as a whole (`PUT .../rooms/{roomId}`,
`PUT .../talk-types/{talkTypeId}`; events `RoomUpdatedEvent`, `TalkTypeUpdatedEvent`; new fields on older events are optional parameters
with a default). Names stay unique per conference (409). Talk types follow the rule of defining and removing them (status `Draft` only) and
must not become longer than the slot of a talk of that type; `RemoveTalkType` refuses a type a submitted talk uses. Rooms may be edited until the
program is published (409 afterwards), but a room scheduled talks sit in keeps its name: the name is copied into the talk's schedule entry, the
conference's talk read model and the Talk BC's submission read model, and none of them follows a rename. Capacity can always be changed.

### Co-speakers

A co-speaker joins a talk only with their consent. The owner (and only the owner) invites a speaker via
`Talk.InviteCoSpeaker` (`POST /api/talks/{id}/co-speakers`, 204; raises `CoSpeakerInvitedEvent`), and takes an invitation back or removes a
co-speaker via `RemoveCoSpeaker` (`DELETE /api/talks/{id}/co-speakers/{speakerId}`; `CoSpeakerInvitationWithdrawnEvent` or `CoSpeakerRemovedEvent`).
The invited speaker answers with `POST /api/talks/{id}/invitation/accept` or `/decline` (`AcceptCoSpeakerInvitation` raises the existing
`CoSpeakerAddedEvent`, which is why co-speakers from before the invitation flow count as agreed; `DeclineCoSpeakerInvitation` raises
`CoSpeakerInvitationDeclinedEvent`). Only the invited speaker may answer: anyone else, and a deleted talk, get 404 (ADR-7). `GET /api/talks/invitations`
lists a speaker's open invitations (`TalkDocument.InvitedSpeakerIds`, index `idx_invitedSpeakerIds`) and `GetTalkNotifications` counts them
in `InvitationCount`. The aggregate enforces: not the owner, no duplicates, no invitation for someone already on the talk, open invitations
and co-speakers together at most `Talk.MaxCoSpeakers` (3), talk not deleted. That the invited speaker
has a profile is checked by the command handler via `ISpeakerReplica.Exists` — the aggregate
cannot see other contexts. An invited speaker cannot read the talk, is not listed in "my talks" and is no part of a submission until they accept. Co-speakers see the talk in "my talks" and via `GET /api/talks/{id}`
(read-only); edit, delete, submit and co-speaker management stay owner-only (403 for a co-speaker, 404 for any other speaker).
Reading the submissions (`GET /api/talks/{id}/submissions`, and `submissions` in `my-talks`) is open to the co-speakers as well; withdrawing stays owner-only (403).

**What is new to a speaker.** The Talk BC tells a speaker what the conference decided or scheduled since they last looked, in the app
only (there is no mail). `TalkSubmissionDocument` stamps `DecisionChangedAt` (`TalkSubmissionStatusUpdater`, for accept/reject) and
`ScheduleChangedAt` (`TalkSubmissionScheduleUpdater`, for schedule/room/unschedule) with the time the event was *projected* (from
`TimeProvider`), so a speaker who looks before the projection caught up is still told afterwards. What each speaker has seen is
`TalkSeenDocument` (one per speaker and talk, so owner and co-speakers are told separately). It is a projection like any other:
`MarkTalksSeenCommandHandler` (`POST /api/talks/seen`, at most 100 ids) loads each talk from the event store, skips ids that are not the
speaker's talks and calls `Talk.MarkSeen`, which raises `TalkSeenBySpeakerEvent`; `TalkSeenBySpeakerEventHandler` writes the document
and queries read it through `ITalkSeenReadModelRepository`. The count therefore follows a moment after the request, and the frontend only
reports talks that show something new (each report is an event). A change is new if it is later than the seen time (or there is none); `TalkNotifications.IsNew`
decides, and `GetMyTalks`/`GetTalkSubmissions` return `HasNewDecision`/`HasNewSchedule`, `GetTalkNotifications` (`GET /api/talks/notifications`)
the number of new submissions for the badge in the navigation.

To find a co-speaker without knowing their id, speakers use the **speaker search**
(`GET /api/speakers?query=&page=&pageSize=`). It belongs to the Speaker BC (it owns the profile
read model), is open to the `Speaker` role only, needs at least 3 characters (`SearchTerm`),
matches case-insensitive substrings of first/last name, never lists the searching speaker, is
paginated (max. page size 20) and returns nothing but id and name. The Talk BC is not involved:
the frontend picks a hit and then calls the usual invite-co-speaker endpoint with its id.

### Cross-BC projections

A context keeps a minimal replica of another's data where it genuinely needs one, fed by
domain events — never a synchronous call or a shared model across the boundary:

- `Talk.Domain.SpeakerManagement.ISpeakerReplica` — `UserId` → `SpeakerId`, plus "does this
  speaker profile exist?" (used when inviting a co-speaker). An *identity index*, not a read
  model: it answers "whose talks are these?", never "what does that profile say". Command handlers may use it (via `ICurrentSpeakerProvider`) to establish ownership
  before loading the aggregate from the event store; that's why it is deliberately not named
  `*ReadModelRepository` and not covered by the CQRS rule below.
- `Talk.Domain.ConferenceManagement.IConferenceReplica` — conference names, so a speaker's
  submission list reads as names rather than ids. Display data only.
- `Talk.Domain.ConferenceManagement.ISubmissionWindowReplica` — "is this conference known to be past its call for speakers
  or its submission deadline?". Backed by the conference replica's `status` (kept current by `ConferenceStatusChangedEventHandler`,
  version-guarded) and `submissionDeadline` (set by the conference's created/details-updated handlers, stored as a UTC point in
  time so it can be compared in a query). "Now" is passed in by the handler from `TimeProvider`, which the API registers as
  `TimeProvider.System` and the acceptance tests replace by an adjustable clock. A hint for
  the submit handler, not the decision; a `*Replica`, not a `*ReadModelRepository`.
- `Conference.Persistence.Projections.ISpeakerDocumentRepository` — speaker profiles, read once
  when a submission is registered to freeze the speaker's details into it.

### Ask and wait for the answer

**If another bounded context can say no to an action, the action is only a request until that context has answered.** It can say
no when the action depends on a rule that this other context owns.

1. The asking context raises an event on its own aggregate and treats the matter as pending (API: `202`).
2. The deciding context checks the rule on its own aggregate, the only authority, and answers with an event that confirms or
   refuses.
3. Only the answer makes the asking context treat the action as done, or drop it.

A `*Replica` in the asking context may turn an obviously hopeless request away at once (`409`), but it lags behind and never
decides.

Two flows work this way: submitting a talk (`Pending` → `Submitted` or `Failed`, see "How a submission works") and
withdrawing a submission. The talk keeps the submission until the conference has confirmed or refused the withdrawal, because
only the Conference aggregate knows for sure whether the talk has been accepted.

**Not affected:** projections that only display another context's data, and facts the other context cannot object to. It just
reacts and confirms nothing (e.g. a renamed conference, a new speaker profile, the organizer's decision on a talk).

Whether data is replicated is not the criterion. A talk type the conference doesn't offer is refused by an answer although the
Talk BC has no replica of talk types; adding a co-speaker relies on `ISpeakerReplica` and needs no answer, because the Speaker
BC has nothing to object to.

## Authentication & authorization

Authentication is currently a self-built construct (`ConferenceExample.Authentication`
under `src/backend/Infrastructure/`) — not a bounded context, just cross-cutting
infrastructure. Per the arc42 solution strategy, it's planned to be replaced later by an
external identity provider (e.g. Keycloak), at which point Identity becomes its own bounded
context with an anti-corruption layer at the boundary. Don't build toward that migration
preemptively — work with the current construct as-is.

Authorization is role-based, with roles defined in code (not yet coming from claims/an IdP).
That's expected to stay as-is for now.

## Layers (per bounded context)

```
API  ──►  Application  ──►  Domain
                  └──────►  Persistence (per bounded context)
```

- **Domain** projects contain aggregates, entities, and value objects. Strong typing is
  enforced via value objects (e.g. `TalkId`, `SpeakerId`, `UserId`, `GuidV7`, `TalkTitle`,
  `Abstract`).
- **Application** projects contain use cases and depend on repository interfaces defined in
  their own Domain project.
- **Persistence** projects are per bounded context (`*.Persistence`) and own that context's
  event store collection, read models, event handlers and event subscriptions.
- **ConferenceExample.API** is the ASP.NET Core entry point. `ServiceCollectionExtensions`
  registers infrastructure and wires each context's `*EventSubscriptions` to the event bus.

### Technical building blocks are duplicated on purpose

Each Domain project (and `ConferenceExample.Authentication`) has its own copy of the same
small set of technical building blocks: `AggregateRoot`, `DomainException`,
`Result`/`Result<T>`/`Error`/`ErrorType`, `IDomainEvent`, `IHandler`, `GuidV7`, `Text`, `GuidExtensions`/`StringExtensions`,
and a couple of generic value objects (`PageRequest`, `Time`). These used to live in a
`SharedKernel` folder/namespace per context, which was misleading — nothing there was
actually shared, each context held a byte-for-byte copy under its own namespace. That folder
has been dissolved; the files now sit directly in each context's Domain project root.

The duplication itself stays, deliberately: these contexts are meant to evolve
independently, and a real shared kernel would mean a shared assembly (and shared release
cadence) coupling all bounded contexts together — exactly the coupling bounded contexts are
meant to avoid. If this ever becomes a real maintenance problem, the fallback is a small
library containing *only* technical types (e.g. `IDomainEvent`, `GuidV7`) — never domain
concepts like `SpeakerId` — but that's a tradeoff to revisit deliberately, not a default.

## Error handling: Result pattern

Expected failures are values, not exceptions (see ADR-6 in
`src/documentation/chapters/09_architecture_decisions.adoc`):

- **Repositories** return `Result<T>` — an unknown aggregate id is `Error.NotFound(...)`
  (never `null`, never a thrown exception).
- **Application handlers and services** return `Result` (commands without a value) or
  `Result<T>` (commands/queries with a value). Propagate a failed repository result
  (`if (result.IsFailure) return result.Error;`) and report ownership violations as
  `Error.NotFound(...)` — non-disclosure: a caller without access gets 404, not 403 (ADR-7;
  `Error.Forbidden` only for co-speakers, see `TalkOwnership`). Don't throw
  `UnauthorizedAccessException`.
- **Controllers** turn the result into a response with `ResultExtensions.Match`
  (`NotFound` → 404, `Forbidden` → 403, as `ProblemDetails`). Adding a new `ErrorType`
  means extending that mapping.
- **Result or exception?** "Expected" means "part of the operation's contract", not
  "frequent". If a correct client can trigger the outcome through its input or identity in
  normal operation (unknown/hidden id, not the owner), it is a `Result`. If the caller broke
  the contract of the code it called, or the system is in a state that shouldn't occur
  (unknown room for an aggregate, violated invariant, unreadable stream), it is an exception.
- **Domain invariants** (a rule an aggregate enforces on its own state) still throw
  `DomainException` (→ 409). Technical failures (concurrency conflict, unreadable event
  stream) stay exceptions too.
- Read-model query handlers follow the same rule: "no such row" (or "not yours" where we
  deliberately hide existence) is `Error.NotFound`, not `null`.
- The browser logs every `4xx` as a console error, so a read that every client makes in normal
  operation must not answer `4xx`. The caller's own profile (`GET /api/speakers/profile`) answers
  `204` while there is none (the controller maps the handler's `NotFound`); the speaker's own lists
  and counters (`my-talks`, `invitations`, `notifications`) answer empty for a speaker without a
  profile.
- Remaining exceptions on purpose: the Conference aggregate throws `NotPartOfConferenceException`
  for a room, talk or talk type that isn't part of it (mapped to 404 by
  `NotPartOfConferenceExceptionHandler`),
  and the authentication infrastructure throws `UnauthorizedAccessException` for bad or missing
  token claims (mapped to 403 by `AuthorizationExceptionHandler`).

`Result`, `Error` and `ErrorType` live in each context's Domain project (duplicated like the
other technical building blocks, with their own unit tests). The `ApiControllers` architecture
rule permits dependencies on the Domain projects and `ConferenceExample.API.Extensions` for
exactly this reason.

## Event sourcing

The system persists via **Event Sourcing** with MongoDB as the event store (optimistic
concurrency via MongoDB transactions; every appended event gets an outbox entry in the same
transaction, and an `OutboxDispatcher` delivers it to the in-process subscribers of the
`InMemoryEventBus` at least once, in order per aggregate, also after a crash or restart). See
`.agents/infrastructure.md` for how delivery works and for running it locally, and ADR-2 in
`src/documentation/chapters/09_architecture_decisions.adoc` for the design rationale.

### Event handlers must be idempotent

Delivery is **at least once**, so a handler can see the same event again — also after later
events of the same aggregate have been applied. When you write or change a projection handler:

- Creating handlers insert **if absent** (`InsertOneIfAbsentAsync`), never overwrite what is there.
- Updating handlers stamp `Version = storedEvent.Version` and write through a version-guarded
  `Update` (only applies when the stored version is lower), so a repeat or a late event changes
  nothing. Replicas without a document version of their own guard the same way (`SpeakerDocument`,
  Talk's `ConferenceDocument`).
- Handlers that move a status forward (Talk's `TalkSubmissionStatusUpdater`, used by the five submission-outcome
  handlers) only move it forward. The three decisions (`Accepted`, `Rejected`, `Waitlisted`) are the exception: the organizer may change
  their mind until the program is published, so a decision applies when its stream version is newer than the last one
  (`TalkSubmissionDocument.DecisionVersion`).
- Handlers that act on the write side (Conference registering a submission and answering a withdrawal request, Talk taking
  that answer) make sure the work is not done twice: they check first, or the aggregate does.
- If a handler needs data that comes from *another* aggregate's events and it is missing, **throw**
  instead of returning: the delivery is retried, and the later event is not dropped.
- Never swallow exceptions in a handler; a failure is what makes the dispatcher retry.

## CQRS: commands and queries

Application projects use one folder per use case (e.g. `CreateTalk/`,
`SubmitTalkToConference/`, `GetTalkById/`),
each following a fixed shape:

- **Command** (write side) — `{UseCase}Command` (input record) +
  `I{UseCase}CommandHandler` / `{UseCase}CommandHandler`. Command handlers rebuild
  aggregate state from the **event store** (via the Domain repository) and append new
  events — never via a ReadModel repository. `ConferenceExample.ArchitectureTests`
  (`EventSourcingRules`) enforces this: a `*CommandHandler` must not depend on or call any
  `*ReadModelRepository` — neither directly nor through another interface that such a class implements. What it has to look up
  beyond the aggregate, it gets from a narrow `*Replica` or `*Lookup` (see "Three interfaces, one projection"); of these, only a
  `*Lookup` may be implemented by a `*ReadModelRepository` class.

  **As a rule, every command ends in a domain event.** Raising events through an aggregate is the only way a command handler
  writes: it never stores state directly, neither in a projection nor in a collection of its own. If a use case seems to need
  that, a domain event is missing (e.g. "the speaker has seen the talk", `TalkSeenBySpeakerEvent`). No event is raised only when
  nothing happens: the command is refused (failed `Result` or exception), or there is nothing to change (e.g.
  `MarkTalksSeenCommandHandler` skips ids that aren't the speaker's talks).
- **Query** (read side) — `{UseCase}Query` (input record) + `I{UseCase}QueryHandler` /
  `{UseCase}QueryHandler`, returning a `{UseCase}Dto`. Query handlers read from
  `*ReadModelRepository` projections, never from the event store.
- **Event** (projection side) — `{Event}Handler` (e.g. `TalkTitleEditedEventHandler` for
  `TalkTitleEditedEvent`) + `I{Event}Handler`, in the Persistence layer under
  `EventHandlers/{Event}/` (the event name without its `Event` suffix, e.g.
  `EventHandlers/TalkTitleEdited/`). Each is wired up in `*EventSubscriptions`, which
  subscribe to the `InMemoryEventBus` and update the projection through its
  `*DocumentRepository` (see below) when the outbox dispatcher delivers an event. Handlers
  must be idempotent (see "Event handlers must be idempotent").

### Handlers stay small: one handler, one interface, one `Handle` method

This holds for **all** handlers — command, query and event handlers alike: one handler class per
command, query or event, behind its own interface `I{Name}Handler`, with exactly one public method
`Handle(...)`. That method is prescribed by the generic `IHandler<TInput, TOutput>` (or
`IHandler<TInput>` for handlers without a result, i.e. event handlers) in each Domain project root:
`I{Name}Handler` only extends it and declares nothing itself, e.g.
`interface IAcceptTalkCommandHandler : IHandler<AcceptTalkCommand, Result>;`.

- A handler never reacts to more than one event (or answers more than one command or query). Two
  events that need the same projection change still get two handlers; if they genuinely share
  code, put it in a small collaborator that is **not** named `*Handler` (e.g. Conference's
  `ConferenceTalkDocumentUpdater`, Talk's `TalkSubmissionStatusUpdater`) and inject it. Handlers
  must not call each other (`HandlerRules`).
- Do **not** add another `Handle…` method to an existing event handler, and do not create a
  catch-all `{Aggregate}EventHandler` collecting the handlers of a whole stream.
- Register each handler as `services.AddScoped<IFooEventHandler, FooEventHandler>()` in the
  Persistence project's `ServiceCollectionExtensions`, and subscribe the **interface** in
  `*EventSubscriptions` with `(h, e) => h.Handle(e)`.
- `ConferenceExample.ArchitectureTests` (`HandlerRules`) enforces the shape: every `I*Handler`
  extends `IHandler`, declares no members of its own, and every `*Handler` class implements its own
  `I{Name}` interface and exposes no public method but `Handle`.

Follow this shape for new use cases rather than improvising a different one. For the
rationale (why CQRS, why event sourcing) see ADR-2 in
`src/documentation/chapters/09_architecture_decisions.adoc`.

### Three interfaces, one projection

A projection's backing Mongo class typically implements up to three narrow,
consumer-specific interfaces rather than one general-purpose repository — Interface
Segregation, not accidental duplication:

- **`*DocumentRepository`** (Persistence layer) — raw CRUD on the storage document
  (`Save`/`Update`/`GetById`/`Delete`). Consumed only by the projection's own event
  handler, to build and update it from events. Not a query API for application code.
- **`*ReadModelRepository`** (Domain layer) — returns the domain-shaped `*ReadModel`.
  Consumed by query handlers. This is the interface the CQRS rule above means by
  "ReadModel repository".
- **`*Replica` / `*Lookup`** (Domain layer) — what a command handler needs to know beyond its
  aggregate, not a read model: typically an identity index (e.g. `UserId` → `SpeakerId`) to
  resolve which aggregate to load from the event store next, or a fact another bounded context
  owns (`ISubmissionWindowReplica`, `ISubmissionOutcomeReplica`). Deliberately not named
  `*ReadModelRepository`, so `EventSourcingRules` doesn't flag command handlers that use it — see e.g.
  `Speaker.Domain.SpeakerManagement.ISpeakerLookup` or
  `Talk.Domain.SpeakerManagement.ISpeakerReplica` for the doc comments explaining why.
  `*Replica` names a cross-BC copy specifically (`*Lookup` stays within the owning BC).

Example: `Speaker.Persistence.Projections.MongoDbSpeakerReadModelRepository` implements
`ISpeakerDocumentRepository`, `ISpeakerReadModelRepository`, and `ISpeakerLookup` — one
Mongo collection, three interfaces, three distinct consumers (event handler, query
handlers, command handlers respectively). Not every projection needs all three; add one
only when a consumer actually needs that shape.

## Layer dependency rules

Enforced automatically by `ConferenceExample.ArchitectureTests` — run it after moving code
between layers to catch violations early.

## Deeper reference

For anything beyond this summary (system context, runtime views, architecture decisions,
quality requirements, glossary), read the arc42 docs under `src/documentation/chapters/`
(AsciiDoc source) or the rendered version at
https://andreaslausen.github.io/ConferenceExample/. See `.agents/documentation.md` for how
to regenerate it.
