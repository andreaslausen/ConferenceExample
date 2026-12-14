// Single entry point for the API layer: configures the generated client (base URL,
// auth header, 401 handling) as a side effect and re-exports the generated SDK + types.
import "./client";

export * from "./generated";
export { getToken, setToken, clearToken } from "./client";
