/** Query parameter of the login and registration pages that names where to go afterwards. */
export const RETURN_PARAM = "next";

const AUTH_PATHS = ["/login", "/register"];

/**
 * Accepts a return target only if it is an internal, relative path ("/organizer/conferences?x=1").
 * Everything else (absolute URLs, "//host", "/\host", "javascript:", the login and registration
 * pages themselves) is rejected, so the parameter cannot be used as an open redirect.
 */
export function safeReturnPath(value: string | null | undefined): string | null {
  if (!value || !value.startsWith("/") || value.startsWith("//") || value.includes("\\")) {
    return null;
  }
  // eslint-disable-next-line no-control-regex
  if (/[\u0000-\u001f\u007f]/.test(value)) return null;
  let url: URL;
  try {
    url = new URL(value, "http://return.invalid");
  } catch {
    return null;
  }
  if (url.origin !== "http://return.invalid") return null;
  if (AUTH_PATHS.includes(url.pathname.replace(/\/+$/, ""))) return null;
  return `${url.pathname}${url.search}${url.hash}`;
}

/** The path of a location as a return target, or null if it is not one worth returning to. */
export function returnPathOf(location: {
  pathname: string;
  search?: string;
  hash?: string;
}): string | null {
  return safeReturnPath(`${location.pathname}${location.search ?? ""}${location.hash ?? ""}`);
}

/** `path` with the return target attached, unchanged if there is no valid target. */
export function withReturnPath(path: string, target: string | null): string {
  const safe = safeReturnPath(target);
  return safe ? `${path}?${RETURN_PARAM}=${encodeURIComponent(safe)}` : path;
}
