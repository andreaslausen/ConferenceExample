# Architecture Documentation

Architecture docs follow the [arc42](https://arc42.org/) template in AsciiDoc format under
`src/documentation/` (source chapters in `src/documentation/chapters/`).

## Build

```bash
./build-docs.sh   # requires Docker
```

Renders the AsciiDoc sources (via Asciidoctor + Asciidoctor Diagram) into `docs/index.html`
and `docs/images/`. The pre-commit hook regenerates docs automatically when `.adoc` files
are staged. CI (`docs-check.yml`) rebuilds them and fails if `docs/` is stale; run the same check
locally with `./scripts/check-docs.sh`. The build always pulls the newest Asciidoctor image, so a new
release of it can make the check fail without a change to the sources; then commit the rebuilt `docs/`.

Published version: https://andreaslausen.github.io/ConferenceExample/

## When to update

Update the relevant chapter under `src/documentation/chapters/` whenever a change affects
system scope, solution strategy, building blocks, runtime behavior, deployment, or an
architecture decision — not just the code.
