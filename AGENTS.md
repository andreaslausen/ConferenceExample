# AGENTS.md

Guidance for AI coding agents (Claude Code, Codex, Cursor, ...) working in this repository.

## Project

Conference management system used in conference talks: .NET 11 / ASP.NET Core backend
(Clean Architecture + DDD, event-sourced) and a React/TypeScript frontend.

## Setup

```bash
./init-hooks.sh   # once after cloning: registers git hooks, installs CSharpier
```

## Everyday commands

```bash
dotnet build                          # backend build (src/backend/ConferenceExample.sln)
dotnet test                           # backend tests
dotnet csharpier .                    # format backend code

cd src/frontend && npm install        # once
cd src/frontend && npm run dev        # frontend dev server (http://localhost:5173)
cd src/frontend && npm run lint
```

## Cloud sessions

In Claude Code cloud sessions `.claude/hooks/session-start.sh` installs the .NET SDK, restores the
dotnet tools and frontend dependencies and starts the Docker daemon, so `dotnet test` (Testcontainers)
and `./build-docs.sh` work out of the box. It is idempotent and does nothing outside cloud sessions.

## Rules that always apply

- `TreatWarningsAsErrors` is enabled for the backend — resolve all compiler warnings.
- Nullable reference types are enabled project-wide.
- Backend tests: unit tests only for the Domain layer (100% line and branch coverage,
  100% mutation score); integration events between bounded contexts via contract tests; everything else via
  Gherkin acceptance tests calling the REST API over HTTP. All use xUnit (+ NSubstitute). Do **not** use FluentAssertions. See `.agents/backend.md`.
- Bounded contexts hear of each other through integration events only; domain events are private to their context. A new
  or changed integration event needs a contract test. See "Integration events" in `.agents/architecture.md`.
- The pre-commit hook auto-formats staged `.cs` files with CSharpier and regenerates
  architecture docs when `.adoc` files are staged — don't bypass it.
- Handlers (command, query **and** event handlers) are small: one class and one interface
  `I{Name}Handler` per command/query/event, with exactly one public `Handle` method (declared by the generic `IHandler<TInput, TOutput>`
  that every `I{Name}Handler` extends). Never add a
  second `Handle…` method to an existing handler. See "Handlers stay small" in
  `.agents/architecture.md`.
- A command that changes something ends in a domain event: the command handler loads the
  aggregate from the event store, calls it and saves it, and has no other way to write. It never
  uses a read model, not even behind a differently named interface; what it has to look up beyond
  the aggregate, it gets from a narrow `*Replica` / `*Lookup`. See "CQRS" in
  `.agents/architecture.md`.
- If another bounded context can say no to an action, the action is only a request until that
  context has confirmed or refused it with an event of its own. A `*Replica` may refuse early
  but never decides. Read projections are not affected. See "Ask and wait for the answer" in
  `.agents/architecture.md`.
- Logging uses `ILogger<T>` with message templates (no string interpolation) and never logs secrets,
  tokens, e-mail addresses or whole commands; command, query and event handlers are logged by the
  `HandlerLoggingProxy`, not by hand. Serilog is referenced by the API only. See "Logging" in
  `.agents/backend.md`.
- A relevant architecture decision (there was a real alternative, and later changes have to
  follow it) gets an ADR in `src/documentation/chapters/09_architecture_decisions.adoc`, in the
  same pull request. See `.agents/documentation.md`.
- No prophylactic explanatory or help texts in the UI. Add such text only when explicitly asked;
  see "UI texts" in `.agents/frontend.md`.

## Pull requests

Describe every pull request with `.github/pull_request_template.md`, in German. Beside what and why it states at a glance the new
handlers (command handlers with the domain events they end in), the new and changed domain events and integration events, the changed API
endpoints and the database changes. `./scripts/pr-facts.sh [base]` collects these facts from the diff;
`.claude/skills/pr-description/SKILL.md` describes how to turn them into the description.

## CI

The workflows in `.github/workflows/` (all but the `claude*` ones) run automatically on pull
requests, each filtered to the paths it checks. What the pre-commit hook does locally (formatting,
documentation) is checked there again, and so are the generated `openapi.json` and frontend types.
Some can additionally be started manually (`workflow_dispatch`).

## Load only when relevant

| Working on...                                         | Read                          |
|--------------------------------------------------------|--------------------------------|
| Backend architecture, bounded contexts, layers, DDD, handlers | `.agents/architecture.md`      |
| Business rules (permissions, limits, statuses), or changing behaviour | `.agents/product.md`           |
| Backend build/test/mutation-testing details, code style, logging | `.agents/backend.md`           |
| Frontend build/lint/dev, API type generation            | `.agents/frontend.md`          |
| Event store, MongoDB, local dev infrastructure          | `.agents/infrastructure.md`    |
| Architecture documentation (arc42) / diagrams           | `.agents/documentation.md`     |
