---
name: pr-description
description: Write the description of a pull request for this repository from the PR template. Use whenever you create or update a pull request, or are asked to describe a branch's changes. It makes sure the description lists, at a glance, the new handlers (command handlers linked to the domain events they end in), the new and changed domain events and integration events, the changed API endpoints and the database changes.
---

# PR description

Every pull request in this repository is described with `.github/pull_request_template.md`. Next to the
functional description (what and why) the reader wants to see **at a glance**:

1. which **handlers** are new (command handlers together with the domain events they result in),
2. which **domain events** are new or changed,
3. which **integration events** (the contracts between bounded contexts) are new, changed or removed,
4. which **API endpoints** changed (concretely: method and path),
5. what changed in the **database**.

Write the description in German, like the existing pull requests. Names of types, endpoints and collections stay as in the code.

## Steps

1. Collect the facts from the diff. `origin/main` is the default base; for a stacked PR pass its parent branch:

   ```bash
   git fetch origin main
   ./scripts/pr-facts.sh              # or: ./scripts/pr-facts.sh origin/<parent-branch>
   ```

   The script lists added/removed handlers (Command, Query, Event), added/changed/removed domain events, the
   command handler → event link, added/changed/removed integration events with their publisher and consumers,
   added/removed/changed endpoints (compares `openapi.json` with the base) and
   the database-related lines of the diff. It is raw material. **Verify it against the code** and fill the gaps:

   - *Command → events*: read the handler, the aggregate method it calls and the events that method raises
     (`RaiseEvent(new …Event`). A method may raise several events (e.g. `ScheduleTalk`) or none in some branches; name every
     event that can result. If a command handler does not end in an event, that violates the rules in `AGENTS.md`
     (see "CQRS"); fix that instead of describing it.
   - *Event handlers*: say in the "Verarbeitet von" column which handler reacts to an event, and in the handler table what it does
     (projection into which read model, reaction in another bounded context).
   - *Integration events*: one row per event type including its version. A change to the published record or to a
     consumer's copy (`IntegrationEvents/Published`, `IntegrationEvents/Consumed`) is a change; also check the
     translator (`*IntegrationEventTranslator`) for an event that is now published in other cases, which the script
     does not see. Say what changed (field, version, consumer) and mention a change that can break a consumer (removed
     or renamed field, new version) as such.
   - *Endpoints*: for each "changed" endpoint say what exactly changed (status code, parameter, request or response
     field). Mention a change that can break an existing client (e.g. `204` → `202`, a removed or renamed field) as such.
     `git diff origin/main -- openapi.json` shows the details. If the API was changed and `openapi.json` is unchanged,
     rebuild the backend first (`dotnet build`), it regenerates the file.
   - *Database*: the event stores (`conference_events`, `talk_events`, `speaker_events`) change whenever an event is
     added or its fields change; read models and replicas (`*_readmodels`, `*_replica`) change with their
     `*Document` classes and projections; also report indexes (`CreateIndex…`) and a new/renamed collection.
     State whether existing data must be migrated. Old events must stay loadable, so a new field of an event is an optional
     parameter with a default, which means no migration. A new or changed projection needs the read model to be rebuilt
     from the events: say so.

2. Fill in `.github/pull_request_template.md` completely:

   - Keep every section and every table heading. A section that does not apply gets "keine" (e.g. "Handler: keine neuen
     Handler") instead of being removed.
   - One row per handler, domain event, integration event, endpoint and collection. Do not leave the placeholder rows (`…`) in.
   - Do not list every touched file; the facts are about handlers, domain and integration events,
     endpoints and the database.
   - "Tests" only states what was really run, with its result.
   - A stacked PR starts with "Gestapelt auf #<Nr>"; any other PR drops that line.

3. Use the result as the PR body: `gh api repos/{owner}/{repo}/pulls -f title=… -f head=… -f base=… -F body=@file`
   (`gh pr create` is not available here), or `PATCH repos/{owner}/{repo}/pulls/{n}` to update the description of an existing one.
   Create a pull request only when asked to. Keep the attribution footer that the session requires at the end.

## Example of the technical part

Illustrative (taken from the request/confirm withdrawal change); fill in your own facts.

```markdown
### Handler

| Handler | Art | Bounded Context | Ergebnis (Domain Events) |
|---|---|---|---|
| `WithdrawTalkSubmissionCommandHandler` | Command | Talk | `TalkWithdrawalRequestedEvent` |
| `TalkWithdrawalRequestedEventHandler` | Event | Conference | – (Conference-Aggregat antwortet mit `TalkSubmissionWithdrawnEvent` oder `TalkWithdrawalRefusedEvent`) |

### Domain Events

| Event | Aggregat / Stream | Neu oder geändert | Verarbeitet von |
|---|---|---|---|
| `TalkWithdrawalRequestedEvent` | Talk | neu | `TalkWithdrawalRequestedEventHandler` (Conference) |
| `TalkWithdrawnFromConferenceEvent` | Talk | geändert (neues optionales Feld `RequestId`) | `TalkWithdrawnFromConferenceEventHandler` (Talk, Conference) |

### Integration Events

| Event (mit Version) | Publisher | Consumer | Änderung | Details |
|---|---|---|---|---|
| `talk.submission-withdrawal-requested.v1` | Talk | Conference | neu | `TalkId`, `ConferenceId`, `RequestId` |

### API

| Endpunkt | Änderung | Details |
|---|---|---|
| `DELETE /api/talks/{id}/submissions/{conferenceId}` | geändert | antwortet `202` statt `204` (Client-relevant); `409`, solange die Rücknahme offen ist |
| `GET /api/talks/{id}/submissions` | geändert | neues Feld `withdrawalRequested` |

### Datenbank (MongoDB)

| Collection | Änderung | Details |
|---|---|---|
| `talk_events` | geändert | neues Event `TalkWithdrawalRequestedEvent`, optionales Feld `RequestId` an `TalkWithdrawnFromConferenceEvent` |
| `talk_submission_readmodels` | geändert | neues Feld `withdrawalRequested`; Projektion neu aufbauen |

Migration bestehender Daten: nicht nötig, gespeicherte Events ohne `RequestId` bleiben ladbar.
```
