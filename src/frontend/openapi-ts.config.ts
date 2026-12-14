import { defineConfig } from "@hey-api/openapi-ts";

// Generates the typed API client (SDK + DTO types) from the backend's openapi.json.
// Run via `npm run generate-api`; the output in src/shared/api/generated is committed.
export default defineConfig({
  input: "../../openapi.json",
  output: "src/shared/api/generated",
  plugins: ["@hey-api/typescript", "@hey-api/sdk", "@hey-api/client-fetch"],
});
