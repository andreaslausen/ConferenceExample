# Frontend

React + TypeScript app in `src/frontend/`, built with Vite, styled with Tailwind CSS v4
and shadcn/ui components.

## Prerequisites

- Node.js v20+ (e.g. via [nvm](https://github.com/nvm-sh/nvm))

## Setup

```bash
cd src/frontend
npm install
```

## Development

Start the backend and its MongoDB event store first (see `.agents/infrastructure.md`),
then:

```bash
cd src/frontend
npm run dev
```

App runs at http://localhost:5173. Requests to `/api/*` are proxied to the backend at
http://localhost:5185.

## Other commands

```bash
npm run build          # type-check and build for production
npm run lint            # ESLint
npm run generate-api   # regenerate TypeScript types from openapi.json
```

## UI texts

Don't add explanatory or help texts to the UI on your own initiative — no descriptions under
headings, no hints that restate a rule the UI already shows through its behavior (e.g. a section
that only appears when an action is possible needs no sentence saying when it is possible).
Labels, confirmation dialogs and error messages are fine. A text that explains why an action is
currently blocked (e.g. a disabled status change) is a response to a concrete state, not
prophylactic. Add anything beyond that only when asked.

## Error messages

The backend's error texts are English and never shown. Every failed request is reported through
`apiErrorText` in `src/shared/lib/apiError.ts`, which maps the API's stable `errorCode`, else a
pattern on the English `detail`, else the HTTP status to a German text. For a new failure the UI
has to tell apart, prefer a backend `errorCode` (`ProblemDetailsExtensions.ErrorCode`, `Error.Code`)
over a new pattern; when you add or reword a backend message the UI can show, update the table
there.

## Testing

There are currently no frontend tests (no unit or component test setup). UI tests with
Playwright are a possible future addition but not planned imminently — don't add a test
framework or write frontend tests unless explicitly asked.

## API type generation

The frontend consumes generated TypeScript types from the backend's OpenAPI spec.
`openapi.json` is (re)generated automatically at the repo root whenever the backend is
built (see `.agents/backend.md`). After backend API changes:

```bash
dotnet build src/backend/ConferenceExample.sln   # regenerates openapi.json
cd src/frontend && npm run generate-api
```
