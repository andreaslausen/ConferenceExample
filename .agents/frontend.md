# Frontend

React + TypeScript app in `src/frontend/`, built with Vite, styled with Tailwind CSS v4
and shadcn/ui components.

## Prerequisites

- Node.js v22.18+ (required by `@hey-api/openapi-ts`; e.g. via [nvm](https://github.com/nvm-sh/nvm))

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
npm run generate-api   # regenerate the typed API client from openapi.json
```

## Testing

There are currently no frontend tests (no unit or component test setup). UI tests with
Playwright are a possible future addition but not planned imminently — don't add a test
framework or write frontend tests unless explicitly asked.

## API type generation

The frontend uses a typed API client (SDK functions + DTO types) generated from the backend's
OpenAPI spec with [`@hey-api/openapi-ts`](https://heyapi.dev) (config: `openapi-ts.config.ts`,
output: `src/shared/api/generated/`, committed, excluded from ESLint — never edit it by hand).
Import everything API-related from `src/shared/api` (the barrel configures base URL, bearer token
and 401 handling), e.g. `getConferenceById({ path: { id } })` and `type GetConferenceByIdDto`;
function names are the backend's `operationId`s. `openapi.json` is (re)generated automatically at the repo root whenever the backend is
built (see `.agents/backend.md`). After backend API changes:

```bash
dotnet build src/backend/ConferenceExample.sln   # regenerates openapi.json
cd src/frontend && npm run generate-api
```
