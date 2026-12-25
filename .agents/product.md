# Product Rules

What the application lets its users do, and which of that is deliberate. How it is built (events, projections, contexts)
is in `.agents/architecture.md`. Product decisions that shape the architecture are recorded there, not here: submissions are
snapshots, a published program does not lock a speaker's talk, and an action another context can refuse is only a request
until it answers.

Update this file when a change alters one of these rules.

Status codes: input that makes no sense is `400`, a request that contradicts the existing state is `409`, something the
caller has no access to is `404` (see ADR-7).

## Accounts and speaker profiles

- Registration needs a valid e-mail format and a password of 8 to 128 characters with a letter and a digit.
- A speaker profile has a name, a biography and optionally a company, a website and up to 3 further links.
- **Speaker search** (`GET /api/speakers?query=&page=&pageSize=`), used to find a co-speaker: `Speaker` role only, at
  least 3 characters, case-insensitive substrings of first/last name, never lists the searching speaker, paginated (max.
  page size 20), returns nothing but id and name (`SearchTerm`).

## Talks and co-speakers

- A talk belongs to a speaker, not to a conference, and can be submitted to several conferences.
- It has exactly one owner and up to 3 co-speakers (`Talk.MaxCoSpeakers`). Optional details: language (`German`/`English`), level
  (`Beginner`/`Intermediate`/`Expert`) and notes for the organizer. The title must not be blank.
- **A co-speaker joins only with their consent.** Only the owner invites a speaker (who needs a profile), takes an
  invitation back or removes a co-speaker. Only the invited speaker may accept or decline; anyone else gets 404.
- Not allowed: inviting the owner, inviting someone already invited or on the talk, more than 3 open invitations and
  co-speakers together, inviting to a deleted talk.
- An invited speaker cannot read the talk, does not see it in "my talks" and is no part of a submission until they accept.
- A co-speaker sees the talk (in "my talks" and `GET /api/talks/{id}`) and its submissions, read-only. Editing, deleting, submitting, withdrawing and managing
  co-speakers stay owner-only (403 for a co-speaker).

## Submissions

- The speaker sees `Pending` → `Submitted` → `Accepted` / `Rejected` / `Waitlisted`, or `Failed` with a reason.
- The conference turns a submission away if it is unknown or not accepting submissions, the submission deadline has
  passed, the talk type is not offered or the talk is already submitted there.
- A deadline that has passed counts even while the call for speakers is still open, because only the organizer closes the
  call. What counts is when the speaker submitted, not when the conference processed it.
- Organizers see the company and links of everyone involved and the speaker's notes. The public program shows language and
  level, but none of those three.
- Once a talk is scheduled, the speaker sees time slot and room, also before the program is published.

### Decisions

- The organizer accepts, rejects or waitlists a submission and may change their mind until the program is published.
- A rejection may carry an optional reason (at most 1000 characters), shown to organizer and speaker. Accepting or
  waitlisting afterwards clears it.
- The waiting list behaves like a rejection except for its label: only an accepted talk belongs in the program, can be
  planned, occupies a room, counts towards publishing and is kept by the conference against a withdrawal.

### Internal review

- The organizer rates a submission (1 to 5 stars) and comments on it (at most 2000 characters). Saving replaces the
  previous review as a whole; saving neither takes it back.
- Only the organizer ever sees it: never the speaker, the program or the schedule. It changes no decision and stays
  editable after publication.
- The organizer's submission list can be filtered by status and minimum rating and sorted by rating.

### Withdrawal

- Only the owner withdraws, and the conference has to confirm it.
- A submission known to be `Accepted` cannot be withdrawn, published or not. One that is still `Pending` cannot be
  withdrawn yet. `Submitted`, `Rejected`, `Waitlisted` and `Failed` ones can.
- While unanswered, the submission stays and cannot be submitted to that conference again; asking again changes nothing.
  After the confirmation it can be submitted again; after a refusal the speaker may ask again.

## What is new to a speaker

- Speakers are told in the app only (there is no mail) what was decided or scheduled since they last looked.
- Owner and co-speakers are told separately: what one has seen stays new to the others.
- Open invitations are counted as well.

## Conferences

- Name, dates and location; optionally a description, a website (absolute http/https URL), notes for speakers and a
  submission deadline.
- A conference name is unique per organizer (case-insensitive, trimmed).
- A new conference does not start before today, and its submission deadline is neither past nor after the start. An update
  judges start and deadline only when they change, so a conference whose date has passed can still be corrected. Calendar
  days are UTC.
- Name and details stay editable until the program is published. Once the call for speakers has been opened, dates, venue
  and address of a complete conference cannot be taken away again, and the dates cannot be moved while a time slot or a
  scheduled talk would lie outside them.
- The public list of conferences accepting submissions contains only those with an open call whose deadline has not passed.

### Talk types and rooms

- A talk type lasts 1 to 720 minutes (`TalkType.MinDurationInMinutes`/`MaxDurationInMinutes`). A room's capacity is
  optional, 1 to 10 000 (`Room.MinCapacity`/`MaxCapacity`). Names are unique per conference.
- Talk types can only be defined, edited and removed while the conference is a draft. One must not become longer than the
  slot of a talk of that type, and one a submitted talk uses cannot be removed.
- Rooms may be edited until the program is published. A room with scheduled talks keeps its name; its capacity can always
  be changed. A room that a talk still has, whatever its status, cannot be removed.

### Planning

- Only accepted talks are planned. A room hosts one accepted talk at a time (overlapping periods collide, touching ones
  don't). A talk needs a time before it gets a room.
- Times and time slots lie on the conference days, and a slot is not shorter than its talk type.
- Any talk with a slot, also a rejected one, can be taken out of the schedule, which clears slot and room.

### The published program is locked

Publishing cannot be undone, deliberately. Afterwards no talk can be accepted, rejected, waitlisted, scheduled, moved to
another room or unscheduled, and the conference's name and details and its rooms cannot be edited, so the program cannot
drift from what was published.
