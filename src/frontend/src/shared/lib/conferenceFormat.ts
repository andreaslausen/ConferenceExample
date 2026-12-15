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

/** Joins the parts of a location that are set; `null` when none is. */
export function formatLocation(
  ...parts: (string | null | undefined)[]
): string | null {
  const present = parts.filter((p): p is string => !!p?.trim());
  return present.length > 0 ? present.join(", ") : null;
}

export const DATES_PENDING = "Datum noch offen";
export const LOCATION_PENDING = "Ort noch offen";
