# Backend: Build, Test, Style

Solution: `src/backend/ConferenceExample.sln`.

## Build & restore

```bash
dotnet build
dotnet restore
```

Builds are meant to give the same result everywhere:

- **SDK:** `global.json` states the minimum SDK; newer feature bands of .NET 11 are accepted
  (`rollForward: latestFeature`). CI installs the SDK from this file.
- **Package versions:** Central Package Management. Every version is in
  `src/backend/Directory.Packages.props`; a `PackageReference` has no `Version`.
- **Lock files:** every project has a `packages.lock.json`. After adding or updating a package run
  `dotnet restore` and commit the changed lock files. CI restores in locked mode and fails if a lock
  file does not match.

## Test strategy

Three kinds of backend tests, nothing in between (the architecture tests check structure, not behaviour):

- **Unit tests — Domain layer only.** Every `*.Domain.UnitTests` project targets aggregates,
  entities, and value objects in isolation. **100% line and branch coverage and a 100% mutation
  score are required** (see Mutation tests below). Application, Persistence, and Infrastructure
  code is *not* unit-tested in isolation — it's covered by the acceptance tests instead.
- **Acceptance tests — API level, Gherkin, over HTTP.** `.feature` files (Reqnroll) drive
  scenarios through the real REST API via `HttpClient` against a `WebApplicationFactory`
  (Testcontainers-backed MongoDB) — no in-process shortcuts to the application layer. `Then`
  steps that assert persisted state must check **both** paths, not just one: read the data back
  straight from the database (e.g. by resolving the read-model repository from the
  `WebApplicationFactory`'s DI container) to confirm it actually landed in MongoDB correctly,
  *and* read it back through the API's own GET endpoint to confirm the read path (routing,
  controller, DTO mapping) returns it correctly too — one can be right while the other is
  broken. These are the only tests exercising Application, Persistence, and Infrastructure
  code. One suite
  (`ConferenceExample.AcceptanceTests`) covers the whole API rather than one project per
  bounded context — there's a single Web API deployable, so the contexts aren't visible at
  the HTTP level anyway (a scenario in one context routinely needs another, e.g. submitting a
  talk needs a conference and a talk type to exist first). `.feature` files and step
  definitions are organized into subfolders per bounded context for readability
  (`Features/Speaker/`, `Features/Talk/`, `StepDefinitions/Talk/`, ...). Scenario state that
  crosses context folders (who is signed in, which conference/talk the steps are about) lives in
  `Infrastructure/ScenarioState.cs`, injected into each binding class — step classes must not
  reach into one another. Assertions on projected state poll via `Infrastructure/Eventually.cs`,
  because read models and cross-context submissions are eventually consistent. Preconditions such as user registration
  must be their own explicit `Given` step (e.g. `Given a speaker is registered`) — never a
  side effect hidden inside a step bound to unrelated Gherkin text (e.g. registering a user
  inside a `Given a conference exists` or `Then ... cannot view ...` step). A reader of the
  `.feature` file must be able to see every precondition without opening the step
  definitions.

- **Contract tests — integration events between bounded contexts** (`ConferenceExample.ContractTests`, no infrastructure).
  `ContractShapeTests` finds all contracts by reflection and compares each consumed record with the published one (same field
  names and types, never `null` where the consumer expects a value, every event published by another context and consumed by
  someone). `*ContractTests` per publisher change a real aggregate, translate its events and read the message with the
  consumer's record; add one for every new or changed integration event, including what must *not* be published.

Do not add new `*.Application.UnitTests` / `*.Persistence.UnitTests` projects, and don't add
scenarios to an acceptance suite that bypass HTTP — write an HTTP-driven Gherkin scenario
instead.

```bash
dotnet test
dotnet test --filter "FullyQualifiedName~Talk"   # single test class or namespace
```

Test projects today:

- `ConferenceExample.ArchitectureTests` — enforces layer dependency rules
- `ConferenceExample.ContractTests` — contracts of the integration events, both sides
- `*.Domain.UnitTests` — unit tests for domain logic only, one project per bounded context
- `ConferenceExample.AcceptanceTests` — the one Gherkin acceptance suite for the whole API
  (currently covers speaker profiles, talk management, talk submission and pagination; add
  scenarios for the other contexts the same way)

```bash
# run just the acceptance suite (starts a MongoDB Testcontainer, needs Docker)
dotnet test src/backend/Tests/ConferenceExample.AcceptanceTests
```

Tools:

- **xUnit** — assertion framework (`Assert.Equal`, `Assert.NotNull`, etc.). **Do not use
  FluentAssertions.**
- **NSubstitute** — mocking framework
- **Reqnroll** — Gherkin `.feature` files + step definitions for acceptance tests
- **Testcontainers** — containerized MongoDB for acceptance/integration tests

## Code coverage

100% line and branch coverage is required for every `*.Domain` project; `backend-ci.yml` fails below it.

```bash
./scripts/run-coverage.sh   # report: TestResults/coverage/report/index.html
```

The script runs every `*.Domain.UnitTests` project with coverlet (`src/backend/coverage.runsettings`
limits the measurement to the Domain assemblies) and checks both thresholds with ReportGenerator, a
local tool (`dotnet tool restore`). It also fails if a `*.Domain` project has no unit test project.
Both thresholds are needed: line coverage alone misses a case that is never taken (`?.`, `??`,
`switch`), branch coverage alone does not count code without any branch. In CI the summary is on the
run's page and the HTML report is the `coverage-report` artifact.

Nothing is excluded from the measurement. If a type really must be, mark it with
`[ExcludeFromCodeCoverage]` and say why in a comment.

## Mutation tests

Mutation score threshold is **100%**, required for `*.Domain.UnitTests` projects (see
`stryker-config.json`).

```bash
./scripts/run-mutation-tests.sh   # runs it for every *.Domain.UnitTests project
./scripts/run-mutation-tests.sh ConferenceExample.Talk.Domain.UnitTests   # only this one

# single project:
cd src/backend/Conference/ConferenceExample.Conference.Domain.UnitTests
dotnet stryker --config-file ../../../../stryker-config.json
```

CI enforces it (`backend-mutation-tests.yml`): on pull requests that touch a Domain or Domain test
project, nightly and on demand, one job per project. The HTML report with the surviving mutants is the
`mutation-report-<project>` artifact of the run. A new `*.Domain.UnitTests` project is picked up by
its name; there is no list to maintain.

## Format

```bash
dotnet csharpier .
```

Runs automatically on staged `.cs` files via the pre-commit hook — don't skip it. CI checks the
whole repository (`dotnet csharpier check .`, workflow `code-gates.yml`).

## Code style

- `TreatWarningsAsErrors` is enabled — all compiler warnings must be resolved.
- The build enforces the style rules of `.editorconfig` (`EnforceCodeStyleInBuild`): file-scoped
  namespaces, namespaces that follow the folder, and naming (`I…` interfaces, PascalCase types,
  members and constants, `_camelCase` private fields, camelCase parameters and locals). Layout is
  CSharpier's job. "One type per file" has no built-in analyzer and is a rule for review.
- Nullable reference types are enabled project-wide.
- Banned APIs (`src/backend/BannedSymbols.txt`): use `DateTimeOffset` instead of
  `DateTime`; use `Guid.CreateVersion7()` instead of `Guid.NewGuid()`.
- Handlers are small: one handler class and one interface per command, query or event, each with
  a single `Handle` method — see "Handlers stay small" in `.agents/architecture.md`. Event
  handlers live in `EventHandlers/{Event}/` of the Persistence project.
- One type per file: every non-private class, record, interface, struct, or enum gets its
  own file, named after the type. Private nested types are exempt.
- No magic strings for things that name a type or enum member elsewhere in the code (event
  type names passed to `IEventBus.Subscribe`/stored as `StoredEvent.EventType`, enum-backed
  read-model status fields, `[Authorize(Roles = ...)]`, etc.) — use `nameof(...)` so renames
  stay in sync. Where the named type lives in another bounded context's Domain project and
  can't be referenced directly (architecture rule, see `.agents/architecture.md`), use a
  `private const string` that mirrors the external type's name, with a comment explaining why
  `nameof` isn't possible there, instead of an inline literal.

- Expected failures (not found, forbidden) are returned as `Result` / `Result<T>`, not thrown
  and not signalled with `null` — see "Error handling: Result pattern" in
  `.agents/architecture.md`.

## Logging

Logging goes through the standard `ILogger<T>`; Serilog is only the provider and sink that the API
(composition root) plugs in. Domain, Application, Persistence, EventStore and Authentication
reference nothing of Serilog (enforced by the dependency rules in `ConferenceExample.ArchitectureTests`).

- **Domain stays free of logging.** Application, Persistence and Infrastructure may depend on
  `Microsoft.Extensions.Logging.Abstractions` only.
- **Message templates, never string interpolation:** `logger.LogInformation("Talk {TalkId} submitted", talkId)`.
  Use `[LoggerMessage]` (source-generated, class `partial`) instead of the `Log…` extension methods,
  as the event store, event bus and outbox dispatcher do.
- **Do not name a template parameter `EventId`** (`{EventId}`, `Guid eventId`): it collides with the
  logging framework's own `EventId` and renders as `{"Id":…,"Name":…}`. Use e.g. `{StoredEventId}`.
- **Levels:**
  - `Information`: relevant functional or technical events (command handled, event stored,
    handler processed an event, user registered or logged in).
  - `Warning`: expected problems (concurrency conflict, refused login, refused registration,
    a business rule or validation that refused a request; a delivery that fails with a `NotProjectedYetException` or
    `ConcurrencyException`, which the retry resolves — from the 6th failed attempt on it is an `Error`).
  - `Error`: unexpected failures, always with the exception (`LogError(ex, …)`), so the stack
    trace is logged. An exception is logged **once**, where it is handled; do not log and rethrow.
  - `Debug`: details (an outbox entry delivered, a query handled).
- **Handlers are not logged by hand.** `AddHandlerLogging()` (API, `Logging/`) puts a proxy in
  front of every command, query and event handler that writes the one line per call: a command and
  an event handler on `Information`, a query on `Debug` (the request log already has one line per
  request). It logs the name of the command or event type, the outcome of a `Result` (error type and
  `Code`) and the duration — not the content of the command. Handlers must be registered as
  `AddScoped<IFooHandler, FooHandler>()` for this. Add your own log line in a handler only for
  something the proxy cannot know.
- **Request log:** one line per HTTP request (`UseSerilogRequestLogging`) with method, path, status
  and duration, and the `TraceId`. The `TraceId` is on every line written during a request.
- **Never log** passwords, tokens, JWT secrets or connection strings. Personal data
  only if needed: log an id (`UserId`), not a name or an e-mail address. Do not log whole commands,
  DTOs or events as objects.
- **Configuration, not code:** level, overrides and sinks live in the `Serilog` section of
  `appsettings*.json` and can be changed per environment variable (`Serilog__MinimumLevel__Default=Debug`,
  `Serilog__MinimumLevel__Override__ConferenceExample.Talk=Warning`). See `.agents/infrastructure.md`.
- **Tests:** the acceptance suite lowers nothing by code but configuration (see
  `AcceptanceTestWebApplicationFactory`: file in the temp directory) and adds a `CapturedLogEvents`
  sink, so a scenario can assert on what was logged (`Features/Logging`).

## OpenAPI

`dotnet build` regenerates `openapi.json` in the repo root automatically (via
`Microsoft.Extensions.ApiDescription.Server`) — no separate script or running instance
needed. The frontend's TypeScript types are generated from it (see
`.agents/frontend.md`).

Commit `openapi.json` and the generated types together with the API change: `code-gates.yml`
rebuilds both and fails on any difference.
