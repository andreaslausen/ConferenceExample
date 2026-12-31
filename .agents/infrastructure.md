# Event Store / Local Infrastructure

The backend persists via **Event Sourcing** with **MongoDB** (Replica Set, required for
multi-document transactions: optimistic concurrency control on append, and writing events and
outbox entries atomically). Events reach their subscribers through a **transactional outbox**
(see below) — not via MongoDB Change Streams.

Each bounded context has its own event store, all backed by the abstract `MongoDbEventStore`
(`src/backend/Infrastructure/ConferenceExample.EventStore`) and the same database. They differ
only in the collection: `conference_events`, `talk_events`, `speaker_events`. Collections and
indexes (unique `(AggregateId, Version)`) are created by the application on startup, so no
init script is needed. Read models and replicas live in further
collections of the same database (`*_readmodels`, `*_replica`), and user accounts in `users`.

## Event delivery (transactional outbox)

`MongoDbEventStore.AppendEvents` inserts the events **and one outbox entry per event** (collection
`event_outbox`, shared by all stores) in the same transaction. So a committed event always has an
outbox entry until it has been delivered, whatever happens to the process afterwards.

The `OutboxDispatcher` (a `BackgroundService` in `ConferenceExample.EventStore`) delivers the
entries to the subscribers registered on `InMemoryEventBus`:

- **At startup** it first works through everything still pending (events committed before a
  crash/restart). After that it is woken by the store right after each commit and polls every
  second as a safety net (retries, entries written by another process).
- **At least once.** An entry gets `DispatchedAt` only after *all* subscribers handled the event.
  A failing subscriber makes the whole delivery fail and be retried, so handlers see events more
  than once and must be idempotent (see `.agents/architecture.md`).
- **Ordering.** Entries are delivered in the order they were written; the entries of one aggregate
  strictly by version. A failed entry is retried with exponential backoff (0.5 s … 30 s) and holds
  back the later entries of *its own aggregate* only; other aggregates carry on.
- **No silent loss.** Every failed attempt is logged (as a warning if it is expected and likely to pass, see "Logging" in
  `.agents/backend.md`, otherwise as an error) and recorded in the entry
  (`Attempts`, `LastError`). There is no dead-letter state: a permanently failing event keeps being
  retried and keeps its aggregate waiting. Find stuck events with
  `db.event_outbox.find({ DispatchedAt: null, Attempts: { $gt: 0 } })`.
- **Retention.** Delivered entries are removed by a TTL index 7 days after delivery.
- **One dispatcher.** Run a single instance: two would deliver the same entries twice and lose the
  ordering. (Several instances would need a lease on the entries, or a real broker.)

### Integration events

What one bounded context tells the others goes through a second outbox, the collection `integration_events`, written by
`MongoDbEventStore.AppendEvents` in the same transaction, delivered by `IntegrationEventDispatcher` to the subscribers of
`InMemoryIntegrationEventBus`. Guarantees and failure handling are those above; stuck messages are found with
`db.integration_events.find({ DispatchedAt: null, Attempts: { $gt: 0 } })`. Messages without a domain event behind them
(the answer about a conference that does not exist) are published with `IIntegrationEventPublisher`; a deterministic id
makes publishing idempotent.

Integration events are **not** expired: they are the log from which a context's replica can be rebuilt (open decision OD-6).
To rebuild, drop the replica and mark its events as undelivered; the dispatcher sends them again, in order, to all
subscribers (handlers are idempotent). For example Talk's copy of the conferences:

```js
db.talk_conference_replica.drop()
db.integration_events.updateMany(
  { EventType: "conference.conference-changed.v1" },
  { $set: { DispatchedAt: null, Attempts: 0, NextAttemptAt: new Date() } }
)
```

Why an outbox and not MongoDB Change Streams with a stored resume token: Change Streams need no
extra collection, but tie delivery to MongoDB's oplog (resume tokens expire with it), give no
per-entry retry/failure bookkeeping and are harder to test. The outbox keeps all of that visible in
one collection and stays broker-agnostic: the dispatcher is the only place that would change if
events were forwarded to RabbitMQ/Kafka.

## Quick start

```bash
./start-local.sh                                               # MongoDB + backend + frontend in one go
# or step by step:
./scripts/dev-start.sh                                         # start MongoDB + Mongo Express
dotnet run --project src/backend/API/ConferenceExample.API      # run the API
```

`start-local.sh` starts MongoDB (via `dev-start.sh`), the backend on http://localhost:5185 and
the Vite frontend on http://localhost:5173; Ctrl+C stops the backend and frontend (MongoDB keeps
running — use `dev-stop.sh`).

## Scripts

```bash
./scripts/dev-start.sh   # start MongoDB and all dev services
./scripts/dev-stop.sh    # stop all dev services (keeps data)
./scripts/dev-reset.sh   # ⚠️ destructive: deletes all data, then starts fresh
```

## Services

- MongoDB: `mongodb://admin:admin123@localhost:27017/?directConnection=true`, database
  `conference_example` (configured under `Database:MongoDB` in the API's `appsettings*.json`)
- Mongo Express (web UI): http://localhost:8081

## Logging

The API logs with Serilog behind `ILogger<T>`, configured entirely by the `Serilog` section of
`appsettings*.json` (`ReadFrom.Configuration`). Rules for writing log statements are in
`.agents/backend.md`; this is the operation side.

- **Console** (coloured when attached to a terminal) and **file** get the same lines:
  `[12:34:56.789 INF] [<TraceId>] <SourceContext>: <message>`. The `TraceId` is empty for lines that
  belong to no request (outbox dispatcher, event handlers).
- **File:** `logs/conference-<yyyyMMdd>.log` relative to the working directory of the API (for
  `dotnet run` that is `src/backend/API/ConferenceExample.API/logs/`, ignored by git). It rolls daily
  and at 50 MB, and keeps the last 14 files. The `logs/` folder of a running container needs to be a
  volume if the logs should outlive it.
- **Levels:** `Information` by default; `Microsoft.AspNetCore`, `System.Net.Http` and `MongoDB`
  on `Warning`; `appsettings.Development.json` sets `ConferenceExample` to `Debug`. Change them
  without code, e.g. `Serilog__MinimumLevel__Default=Debug` or
  `Serilog__MinimumLevel__Override__ConferenceExample.EventStore=Warning`, and turn a sink's path
  with `Serilog__WriteTo__File__Args__path=/var/log/conference/api-.log`.
- **One line per HTTP request** (`HTTP POST /api/… responded 200 in 12.3 ms`), one line per
  command and per event handler (`Information`), per query (`Debug`), and per stored batch of events.
  Refusals (refused login or registration, concurrency conflict, a rule that refused a request) are
  `Warning`, just as deliveries that were merely too early or met a concurrent change; unexpected failures `Error` with the stack trace, also those of event handlers and of the
  outbox dispatcher.
- **Start-up:** a bootstrap logger writes to the console until the configuration is read, so a
  failure while building the host (configuration, services) is logged as `Fatal`; the logs are
  flushed when the process ends.
- **Not in the log:** passwords, tokens, secrets, connection strings, e-mail addresses, whole
  commands. A central log management (Seq, ELK, Application Insights, OpenTelemetry) can be added
  later as one more sink in the configuration.

## Details and troubleshooting

Full script documentation (logs, keyfile regeneration, port conflicts, transaction errors,
backup/restore, etc.) is in `scripts/README.md`.

## Supply chain

- **Updates:** Dependabot (`.github/dependabot.yml`) opens grouped pull requests every week for NuGet
  (including the local tools), npm and GitHub Actions.
- **Known vulnerabilities:** `dependency-scan.yml` fails on a vulnerable NuGet package (any
  severity) and on an npm package from severity `high`, on pull requests and weekly. Locally:
  `./scripts/check-vulnerable-packages.sh` and `npm audit --audit-level=high` in `src/frontend`.
- **Code:** `codeql.yml` analyzes C# and JavaScript/TypeScript; results are in the repository's
  Security tab.
- **Secrets:** secret scanning and push protection are repository settings (Settings → Advanced
  Security), not files. The JWT secret in `appsettings.json` and the MongoDB credentials in
  `docker-compose.yml` are demo values for local use only. Do not exclude these files from scanning:
  a real secret that ends up there has to be found.

## Production considerations

The local setup is a demo setup. For production:

- **Event bus**: the outbox makes delivery survive crashes, but `InMemoryEventBus` still only
  invokes the handlers inside the one process that runs the dispatcher (the same holds for integration events). Multiple instances need
  either a lease on the outbox entries or a shared broker (RabbitMQ/Kafka) fed by the dispatcher.
  Also consider a dead-letter state for events that fail permanently.
- **MongoDB**: run a real replica set with several nodes (transactions need one), and use
  credentials other than the local `admin`/`admin123`.
