const DATE_FORMAT = new Intl.DateTimeFormat("de-DE", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
});

/** Formats a conference's date range; `null` while the dates are not set yet. */
export function formatDateRange(
  start: string | null | undefined,
  end: string | null | undefined,
): string | null {
  if (!start || !end) return null;
  return `${DATE_FORMAT.format(new Date(start))} – ${DATE_FORMAT.format(new Date(end))}`;
}

const DATE_TIME_FORMAT = new Intl.DateTimeFormat("de-DE", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit",
});

/** E.g. "01.03.2027, 12:00", in the viewer's time zone. */
export function formatDateTime(iso: string): string {
  return DATE_TIME_FORMAT.format(new Date(iso));
}

/** Whether the conference's submission deadline (if it has one) is behind us. */
export function isSubmissionDeadlinePassed(deadline: string | null | undefined): boolean {
  return !!deadline && new Date(deadline).getTime() < Date.now();
}

/** Calendar day (`YYYY-MM-DD`, local time) the given instant falls on; used to group a program by day. */
export function dayKey(iso: string): string {
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

const DAY_LONG_FORMAT = new Intl.DateTimeFormat("de-DE", {
  weekday: "long",
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
});

const DAY_SHORT_FORMAT = new Intl.DateTimeFormat("de-DE", {
  weekday: "short",
  day: "2-digit",
  month: "2-digit",
});

/** E.g. "Montag, 18.05.2027". */
export function formatDayLong(iso: string): string {
  return DAY_LONG_FORMAT.format(new Date(iso));
}

/** E.g. "Mo., 18.05."; compact enough for a tab. */
export function formatDayShort(iso: string): string {
  return DAY_SHORT_FORMAT.format(new Date(iso));
}

/** Joins the parts of a location that are set; `null` when none is. */
export function formatLocation(
  ...parts: (string | null | undefined)[]
): string | null {
  const present = parts.filter((p): p is string => !!p?.trim());
  return present.length > 0 ? present.join(", ") : null;
}

export const DATES_PENDING = "Datum noch offen";
export const LOCATION_PENDING = "Ort noch offen";
