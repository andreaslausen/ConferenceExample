// A conference day is a calendar day, not a moment: the backend judges conference dates by their UTC
// calendar day, so they are shown, entered and sent in UTC whatever the viewer's time zone is.
const DATE_FORMAT = new Intl.DateTimeFormat("de-DE", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  timeZone: "UTC",
});

/** The calendar day (`YYYY-MM-DD`, UTC) of a conference's start or end, as `<input type="date">` expects it. */
export function toConferenceDay(iso: string | null | undefined): string {
  return iso ? new Date(iso).toISOString().slice(0, 10) : "";
}

/**
 * What to send for a conference day picked in `<input type="date">`: midnight UTC of that day, so the
 * day is the same everywhere. A value the conference already has stays as it is while its day is
 * unchanged (older conferences may carry a time of day, which is not lost by saving the form).
 */
export function conferenceDayToIso(day: string, current?: string | null): string | null {
  if (!day) return null;
  if (current && toConferenceDay(current) === day) return current;
  return `${day}T00:00:00.000Z`;
}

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

/** A moment (e.g. the submission deadline) as `YYYY-MM-DDTHH:MM` in the viewer's time zone, as `<input type="datetime-local">` expects it. */
export function toDateTimeInputValue(iso: string | null | undefined): string {
  if (!iso) return "";
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/** The moment a `datetime-local` value (read in the viewer's time zone) stands for, as an ISO string. */
export function dateTimeInputToIso(value: string): string | null {
  return value ? new Date(value).toISOString() : null;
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
