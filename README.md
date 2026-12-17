# ConferenceExample

This is an example which I use in some of my conference talks: a conference management
system with an ASP.NET Core backend (Clean Architecture, DDD, Event Sourcing) and a
React/TypeScript frontend.

![](logo.png)

## ⚠️ Disclaimer

**This is an example project for demonstration and educational purposes only.** It is **not production-ready** and has **not been reviewed for security concerns**. Do not use this code in production environments without thorough review, testing, and security hardening.

## Getting Started

### Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/)
- [Node.js](https://nodejs.org/) (e.g. via [nvm](https://github.com/nvm-sh/nvm))

### Setup (once after cloning)

```bash
./init-hooks.sh                 # registers git hooks, installs CSharpier
cd src/frontend && npm install
```

The pre-commit hook formats staged C# files with CSharpier and regenerates the architecture
docs when `.adoc` files are staged. Don't bypass it.

### Run

```bash
./scripts/dev-start.sh                                       # 1. MongoDB + Mongo Express
dotnet run --project src/backend/API/ConferenceExample.API   # 2. Backend  → http://localhost:5185
cd src/frontend && npm run dev                               # 3. Frontend → http://localhost:5173
```

The frontend proxies `/api/*` to the backend. Mongo Express is available at http://localhost:8081.

Registering as an organizer needs an invitation code. In the Development environment (the default
launch profiles and `start-local.sh`) it is the development value `dev-organizer-code`, set in
`appsettings.Development.json`. Speakers register freely.

```bash
./scripts/dev-stop.sh    # Stop dev services (keeps data)
./scripts/dev-reset.sh   # Reset dev services (deletes all data!)
```

More details: [scripts/README.md](scripts/README.md).

## Everyday commands

```bash
dotnet build                       # Build backend (also regenerates openapi.json)
dotnet test                        # Backend tests (acceptance tests need Docker)
dotnet csharpier .                 # Format backend code

cd src/frontend
npm run lint                       # Lint
npm run build                      # Type-check and build
npm run generate-api               # Regenerate API types from openapi.json (build backend first)
```

## Deployment constraint: run exactly one backend instance

The backend **must run as a single instance**. Do not scale it horizontally (several pods,
containers or processes behind a load balancer). Events are published through a transactional
outbox (`event_outbox` collection), and the `OutboxDispatcher` that delivers them to the
subscribers (read models, other bounded contexts) assumes it is the only one:

- With two or more instances, every instance would pick up the same outbox entries, so handlers
  run several times and the delivery order per aggregate is no longer guaranteed.
- The `InMemoryEventBus` only reaches handlers in the process that runs the dispatcher.

Running more than one instance is only possible after adding a lease on the outbox entries or a
message broker (RabbitMQ/Kafka) fed by the dispatcher. Details:
[Consequences and Known Limitations](https://andreaslausen.github.io/ConferenceExample/#concept-limitations)
in the architecture documentation and [.agents/infrastructure.md](.agents/infrastructure.md).

## Architecture Documentation

The arc42 documentation (AsciiDoc, in [src/documentation/](src/documentation/)) is published at
**https://andreaslausen.github.io/ConferenceExample/**. To build it locally (requires Docker):

```bash
./build-docs.sh
```

### Reusing the documentation setup in your own project

You can adopt the *technical setup* of this architecture documentation (toolchain, folder
layout, build, git hook, publishing, agent instructions) for your own project, **without
copying any of the content**. Open your project in an AI coding agent, make this repository
available to it (e.g. clone it next to your project) and use a prompt like the following:

```text
I want to set up architecture documentation in this repository, using the same technical
approach as https://github.com/andreaslausen/ConferenceExample. Use that repository as the
reference for the setup only. Do NOT copy any of its content (no text, no diagrams, no
glossary, no ADRs, no domain terms such as speakers, talks or conferences).

Take over the following technical building blocks. Look at the reference files first and
adapt them to this project (paths, project name, existing tooling, existing conventions):

1. Structure (reference: src/documentation/)
   - arc42 template in AsciiDoc: one entry file `src/documentation/arc42-template.adoc`
     (title, `:toc: left`, `:toclevels: 3`, `:sectnums:`, `:imagesdir: images`,
     `:source-highlighter: highlight.js`, `:doctype: book`) that includes the twelve
     chapter files `src/documentation/chapters/01_...adoc` to `12_...adoc` with
     `include::...[leveloffset=+1]`.
   - Create the chapters as skeletons only: the chapter title and the standard arc42
     section headings, each with a one-line placeholder. No invented content.
   - Diagrams as code: PlantUML blocks inside the AsciiDoc files, written as
     `[plantuml, <diagram-name>, png]` followed by a `....` literal block with
     `@startuml ... @enduml`. No binary diagram sources, no manually exported images.
   - Anchors such as `[[concept-xyz]]` and cross-references such as `<<concept-xyz>>`
     for links between chapters.

2. Build (reference: build-docs.sh)
   - A `build-docs.sh` that renders the AsciiDoc into `docs/index.html` and `docs/images/`
     using the Docker image `asciidoctor/docker-asciidoctor` with `-r asciidoctor-diagram`,
     so that the only prerequisite is Docker.
   - The generated `docs/` folder is committed to the repository.

3. Git hook (reference: .githooks/pre-commit and init-hooks.sh)
   - A pre-commit hook in `.githooks/` that runs `build-docs.sh` and stages `docs/`
     whenever files below `src/documentation/` are staged, so that the committed HTML never
     lags behind the sources.
   - An `init-hooks.sh` that sets `git config core.hooksPath .githooks` and makes the hooks
     executable. If this project already has hooks, extend them instead of replacing them.

4. Publishing
   - Publish the `docs/` folder with GitHub Pages. Tell me which repository setting I have
     to change. Do not change repository settings yourself.

5. Instructions for AI coding agents (reference: AGENTS.md, CLAUDE.md,
   .agents/documentation.md)
   - A file `.agents/documentation.md` that describes the documentation setup: where the
     sources are, how to build, that the pre-commit hook rebuilds the docs, where the
     published version lives, and a "When to update" rule: whenever a change affects system
     scope, solution strategy, building blocks, runtime behavior, deployment or an
     architecture decision, the relevant chapter is updated as well, not just the code.
   - A row for it in the "Load only when relevant" table in AGENTS.md, plus the rule that the
     pre-commit hook must not be bypassed. If AGENTS.md or CLAUDE.md do not exist yet,
     create them (CLAUDE.md contains just `@AGENTS.md`).

6. README
   - A short "Architecture Documentation" section with the link to the published version and
     the `./build-docs.sh` command.

Work in this order: first show me a short plan listing the files you will create or change.
Then implement it, run `./build-docs.sh` once to verify that the build works, and commit
the sources together with the generated `docs/` folder. Do not fill the chapters with
content; that is a separate step.
```

## AI coding agents

See [AGENTS.md](AGENTS.md).
