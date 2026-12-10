# Event Store / Local Infrastructure

The backend persists via **Event Sourcing** with **MongoDB** (Replica Set, required for
multi-document transactions used by optimistic concurrency control on append). Events are
published in-process via an `InMemoryEventBus` after a successful append — not via MongoDB
Change Streams.

Each bounded context has its own event store, all backed by the abstract `MongoDbEventStore`
(`src/backend/Infrastructure/ConferenceExample.EventStore`) and the same database. They differ
only in the collection: `conference_events`, `talk_events`, `speaker_events`. Collections and
indexes (unique `(AggregateId, Version)`) are created by the application on startup, so no
init script is needed. Read models and replicas live in further
collections of the same database (`*_readmodels`, `*_replica`), and user accounts in `users`.
The event bus is a single-process, non-durable FIFO queue that de-duplicates by event id.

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

## Details and troubleshooting

Full script documentation (logs, keyfile regeneration, port conflicts, transaction errors,
backup/restore, etc.) is in `scripts/README.md`.

## Production considerations

The local setup is a demo setup. For production:

- **Event bus**: `InMemoryEventBus` only dispatches within the process that appended the
  event, and events are not redelivered after a crash. Multiple instances need a shared bus
  (RabbitMQ/Kafka) or MongoDB Change Streams.
- **MongoDB**: run a real replica set with several nodes (transactions need one), and use
  credentials other than the local `admin`/`admin123`.
