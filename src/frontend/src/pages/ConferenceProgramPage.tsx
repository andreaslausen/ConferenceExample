import { useState, useEffect } from "react";
import { useParams } from "react-router-dom";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Sheet } from "../shared/components/Dialog";
import { SpeakerInfo, WebsiteLink } from "../shared/components/ConferenceCallInfo";
import { Skeleton } from "../shared/components/Skeleton";
import { languageLabel, levelLabel } from "../shared/lib/talkDetails";
import {
  DATES_PENDING,
  LOCATION_PENDING,
  dayKey,
  formatDateRange,
  formatDayLong,
  formatDayShort,
  formatLocation,
} from "../shared/lib/conferenceFormat";

type ConferenceDetail = components["schemas"]["GetConferenceByIdDto"];
type ProgramEntry = components["schemas"]["GetConferenceProgramDto"];

interface TimeSlot {
  key: string;
  start: string;
  end: string;
}

interface Room {
  id: string;
  name: string;
}

interface ProgramFilter {
  talkTypeId: string;
  tag: string;
}

function formatTime(iso: string): string {
  return new Intl.DateTimeFormat("de-DE", {
    hour: "2-digit",
    minute: "2-digit",
  }).format(new Date(iso));
}

interface ProgramDay {
  key: string;
  /** Any instant of the day, for formatting. */
  sample: string;
  entries: ProgramEntry[];
}

/** Groups the scheduled entries by calendar day, earliest day first. */
function groupByDay(entries: ProgramEntry[]): ProgramDay[] {
  const days = new Map<string, ProgramDay>();
  for (const e of entries) {
    if (e.slotStart === null || e.roomId === null) continue;
    const key = dayKey(e.slotStart);
    const day = days.get(key) ?? { key, sample: e.slotStart, entries: [] };
    day.entries.push(e);
    days.set(key, day);
  }
  return [...days.values()].sort((a, b) => a.key.localeCompare(b.key));
}

/** The entries that match the chosen talk type and tag; an empty choice matches everything. */
function applyFilter(entries: ProgramEntry[], filter: ProgramFilter): ProgramEntry[] {
  return entries.filter(
    (e) =>
      (filter.talkTypeId === "" || e.talkTypeId === filter.talkTypeId) &&
      (filter.tag === "" || e.tags.includes(filter.tag)),
  );
}

function FilterSelect({
  id,
  label,
  value,
  onChange,
  options,
}: {
  id: string;
  label: string;
  value: string;
  onChange: (value: string) => void;
  options: { value: string; label: string }[];
}) {
  return (
    <div className="flex min-w-0 items-center gap-2">
      <label htmlFor={id} className="text-sm font-medium">
        {label}
      </label>
      <select
        id={id}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        className="border-input bg-background focus-visible:ring-ring h-9 min-w-0 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none"
      >
        <option value="">Alle</option>
        {options.map((o) => (
          <option key={o.value} value={o.value}>
            {o.label}
          </option>
        ))}
      </select>
    </div>
  );
}

function TagList({ tags }: { tags: string[] }) {
  return (
    <div className="flex flex-wrap gap-1">
      {tags.map((tag) => (
        <span
          key={tag}
          className="bg-secondary text-secondary-foreground rounded-full px-2.5 py-0.5 text-xs"
        >
          {tag}
        </span>
      ))}
    </div>
  );
}

function EntryDetails({ entry }: { entry: ProgramEntry }) {
  const label = "text-muted-foreground text-xs font-medium uppercase tracking-wide";
  return (
    <div className="space-y-4">
      {entry.slotStart && entry.slotEnd && (
        <div>
          <p className={label}>Zeit und Ort</p>
          <p className="mt-1 text-sm">
            {formatDayLong(entry.slotStart)}, {formatTime(entry.slotStart)} –{" "}
            {formatTime(entry.slotEnd)}
            {entry.roomName && ` · ${entry.roomName}`}
          </p>
        </div>
      )}
      {entry.talkTypeName && (
        <div>
          <p className={label}>Talk-Typ</p>
          <p className="mt-1 text-sm">{entry.talkTypeName}</p>
        </div>
      )}
      <div>
        <p className={label}>Speaker</p>
        <p className="mt-1 text-sm">{[entry.speakerName, ...entry.coSpeakerNames].join(", ")}</p>
      </div>
      {(entry.language || entry.level) && (
        <div>
          <p className={label}>Sprache und Level</p>
          <p className="mt-1 text-sm">
            {[languageLabel(entry.language), levelLabel(entry.level)].filter(Boolean).join(" · ")}
          </p>
        </div>
      )}
      {entry.tags.length > 0 && (
        <div>
          <p className={label}>Tags</p>
          <div className="mt-1">
            <TagList tags={entry.tags} />
          </div>
        </div>
      )}
      <div>
        <p className={label}>Abstract</p>
        <p className="mt-1 text-sm leading-relaxed whitespace-pre-wrap">{entry.abstract}</p>
      </div>
    </div>
  );
}

function StatusBadge({ status }: { status: string }) {
  const labels: Record<string, string> = {
    Draft: "Entwurf",
    CallForSpeakers: "Call for Speakers",
    CallForSpeakersClosed: "Call for Speakers geschlossen",
    ProgramPublished: "Programm veröffentlicht",
  };
  const colors: Record<string, string> = {
    Draft: "bg-muted text-muted-foreground",
    CallForSpeakers: "bg-primary/10 text-primary",
    CallForSpeakersClosed: "bg-amber-100 text-amber-800 dark:bg-amber-900/30 dark:text-amber-400",
    ProgramPublished: "bg-green-100 text-green-800 dark:bg-green-900/30 dark:text-green-400",
  };
  return (
    <span
      className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${colors[status] ?? "bg-muted text-muted-foreground"}`}
    >
      {labels[status] ?? status}
    </span>
  );
}

function ConferenceHeaderSkeleton() {
  return (
    <div className="mb-8 space-y-3">
      <Skeleton className="h-8 w-64" />
      <Skeleton className="h-4 w-48" />
      <Skeleton className="h-4 w-40" />
    </div>
  );
}

function ProgramGridSkeleton() {
  return (
    <div className="overflow-x-auto">
      <div className="min-w-[600px] space-y-2">
        <div className="grid gap-2" style={{ gridTemplateColumns: "120px repeat(3, 1fr)" }}>
          {Array.from({ length: 4 }).map((_, i) => (
            <Skeleton key={i} className="h-10 rounded-md" />
          ))}
        </div>
        {Array.from({ length: 3 }).map((_, row) => (
          <div
            key={row}
            className="grid gap-2"
            style={{ gridTemplateColumns: "120px repeat(3, 1fr)" }}
          >
            {Array.from({ length: 4 }).map((_, col) => (
              <Skeleton key={col} className="h-20 rounded-md" />
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}

function buildGrid(entries: ProgramEntry[]): {
  slots: TimeSlot[];
  rooms: Room[];
  lookup: Map<string, ProgramEntry>;
} {
  const scheduled = entries.filter((e) => e.slotStart !== null && e.roomId !== null);

  const slotMap = new Map<string, TimeSlot>();
  const roomMap = new Map<string, Room>();

  for (const e of scheduled) {
    const key = `${e.slotStart}|${e.slotEnd}`;
    if (!slotMap.has(key)) {
      slotMap.set(key, { key, start: e.slotStart!, end: e.slotEnd! });
    }
    if (!roomMap.has(e.roomId!)) {
      roomMap.set(e.roomId!, { id: e.roomId!, name: e.roomName ?? "" });
    }
  }

  const slots = [...slotMap.values()].sort(
    (a, b) => new Date(a.start).getTime() - new Date(b.start).getTime(),
  );
  const rooms = [...roomMap.values()].sort((a, b) => a.name.localeCompare(b.name));

  const lookup = new Map<string, ProgramEntry>();
  for (const e of scheduled) {
    const key = `${e.slotStart}|${e.slotEnd}|${e.roomId}`;
    lookup.set(key, e);
  }

  return { slots, rooms, lookup };
}

function ProgramGrid({
  entries,
  onSelect,
}: {
  entries: ProgramEntry[];
  onSelect: (entry: ProgramEntry) => void;
}) {
  const { slots, rooms, lookup } = buildGrid(entries);
  return (
    <div className="overflow-x-auto">
      <table className="min-w-full border-separate border-spacing-1">
        <thead>
          <tr>
            <th className="text-muted-foreground w-28 px-2 py-2 text-left text-xs font-medium">
              Zeit
            </th>
            {rooms.map((room) => (
              <th
                key={room.id}
                className="bg-muted rounded-md px-3 py-2 text-left text-xs font-medium"
              >
                {room.name}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {slots.map((slot) => (
            <tr key={slot.key}>
              <td className="text-muted-foreground w-28 px-2 py-2 align-top text-xs">
                <div>{formatTime(slot.start)}</div>
                <div>{formatTime(slot.end)}</div>
              </td>
              {rooms.map((room) => {
                const cellKey = `${slot.start}|${slot.end}|${room.id}`;
                const entry = lookup.get(cellKey);
                return (
                  <td key={room.id} className="align-top">
                    {entry ? (
                      <button
                        type="button"
                        onClick={() => onSelect(entry)}
                        className="bg-card border-border hover:bg-accent focus-visible:ring-ring block h-full w-full rounded-md border p-3 text-left focus-visible:ring-2 focus-visible:outline-none"
                      >
                        <p className="text-sm font-medium leading-snug break-words">
                          {entry.talkTitle}
                        </p>
                        <p className="text-muted-foreground mt-1 text-xs break-words">
                          {[entry.speakerName, ...entry.coSpeakerNames].join(", ")}
                        </p>
                        {entry.talkTypeName && (
                          <p className="text-muted-foreground mt-1 text-xs">{entry.talkTypeName}</p>
                        )}
                      </button>
                    ) : (
                      <div className="bg-muted/30 h-full min-h-[4rem] rounded-md" />
                    )}
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default function ConferenceProgramPage() {
  const { id } = useParams<{ id: string }>();
  const [conference, setConference] = useState<ConferenceDetail | null>(null);
  const [program, setProgram] = useState<ProgramEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [selectedKey, setSelectedKey] = useState<string | null>(null);
  const [filter, setFilter] = useState<ProgramFilter>({
    talkTypeId: "",
    tag: "",
  });
  const [openEntry, setOpenEntry] = useState<ProgramEntry | null>(null);

  // Reset to the loading state during render when the conference changes (not inside the effect).
  const [loadedId, setLoadedId] = useState(id);
  if (loadedId !== id) {
    setLoadedId(id);
    setLoading(true);
    setError(null);
  }

  useEffect(() => {
    if (!id) return;
    let cancelled = false;

    Promise.all([
      apiClient.GET("/api/Conferences/{id}", { params: { path: { id } } }),
      apiClient.GET("/api/Conferences/{id}/program", {
        params: { path: { id } },
      }),
    ]).then(([confResult, programResult]) => {
      if (cancelled) return;
      if (confResult.error || !confResult.data) {
        setError("Konferenz konnte nicht geladen werden.");
        setLoading(false);
        return;
      }
      setConference(confResult.data);
      setProgram(programResult.data ?? []);
      setLoading(false);
    });

    return () => {
      cancelled = true;
    };
  }, [id]);

  if (loading) {
    return (
      <div className="mx-auto max-w-7xl px-4 py-8">
        <ConferenceHeaderSkeleton />
        <ProgramGridSkeleton />
      </div>
    );
  }

  if (error || !conference) {
    return (
      <div className="mx-auto max-w-7xl px-4 py-8">
        <p role="alert" className="text-destructive text-sm">
          {error ?? "Konferenz nicht gefunden."}
        </p>
      </div>
    );
  }

  const hasScheduled = groupByDay(program).length > 0;
  const talkTypes = [
    ...new Map(program.filter((e) => e.talkTypeName).map((e) => [e.talkTypeId, e.talkTypeName])),
  ]
    .map(([value, label]) => ({ value, label }))
    .sort((a, b) => a.label.localeCompare(b.label));
  const tags = [...new Set(program.flatMap((e) => e.tags))]
    .sort((a, b) => a.localeCompare(b))
    .map((tag) => ({ value: tag, label: tag }));
  const days = groupByDay(applyFilter(program, filter));
  const todayKey = dayKey(new Date().toISOString());
  // Show the first day, or today while the conference is running.
  const selectedDay =
    days.find((d) => d.key === selectedKey) ?? days.find((d) => d.key === todayKey) ?? days[0];

  return (
    <div className="mx-auto max-w-7xl px-4 py-8">
      {/* Conference header */}
      <div className="mb-8">
        <div className="mb-2 flex flex-wrap items-center gap-3">
          <h1 className="text-2xl font-semibold">{conference.name}</h1>
          <StatusBadge status={conference.status} />
        </div>
        <p className="text-muted-foreground text-sm">
          {formatDateRange(conference.startDate, conference.endDate) ?? DATES_PENDING}
        </p>
        <p className="text-muted-foreground text-sm">
          {formatLocation(conference.locationName, conference.city, conference.country) ??
            LOCATION_PENDING}
        </p>
        {conference.website && (
          <p className="mt-1">
            <WebsiteLink website={conference.website} />
          </p>
        )}
        {conference.description && (
          <p className="mt-4 max-w-3xl text-sm leading-relaxed whitespace-pre-wrap">
            {conference.description}
          </p>
        )}
        {conference.status === "CallForSpeakers" && (
          <div className="mt-4 max-w-3xl">
            <SpeakerInfo
              submissionDeadline={conference.submissionDeadline}
              speakerNotes={conference.speakerNotes}
            />
          </div>
        )}
      </div>

      <div className="mb-4 flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <h2 className="text-lg font-medium">Programm</h2>
        {hasScheduled && (
          <a
            href={`/api/Conferences/${conference.id}/program.ics`}
            download="program.ics"
            className="border-input hover:bg-accent inline-flex h-9 items-center rounded-md border px-3 text-sm"
          >
            Kalender (.ics)
          </a>
        )}
      </div>

      {!hasScheduled ? (
        <div className="flex flex-col items-center justify-center py-16 text-center">
          <p className="text-muted-foreground">
            Für diese Konferenz ist noch kein Programm veröffentlicht.
          </p>
        </div>
      ) : (
        <>
          {(talkTypes.length > 1 || tags.length > 0) && (
            <div className="mb-4 flex flex-wrap gap-x-4 gap-y-2">
              {talkTypes.length > 1 && (
                <FilterSelect
                  id="filter-talk-type"
                  label="Talk-Typ"
                  value={filter.talkTypeId}
                  onChange={(talkTypeId) => setFilter({ ...filter, talkTypeId })}
                  options={talkTypes}
                />
              )}
              {tags.length > 0 && (
                <FilterSelect
                  id="filter-tag"
                  label="Tag"
                  value={filter.tag}
                  onChange={(tag) => setFilter({ ...filter, tag })}
                  options={tags}
                />
              )}
            </div>
          )}
          {days.length === 0 ? (
            <p className="text-muted-foreground py-8 text-center text-sm">
              Keine Talks für diese Auswahl.
            </p>
          ) : (
            <>
              {days.length > 1 && (
                <div
                  className="mb-4 flex gap-1 overflow-x-auto border-b"
                  role="tablist"
                  aria-label="Konferenztage"
                >
                  {days.map((day) => (
                    <button
                      key={day.key}
                      id={`day-tab-${day.key}`}
                      role="tab"
                      aria-selected={day.key === selectedDay.key}
                      aria-controls="day-panel"
                      onClick={() => setSelectedKey(day.key)}
                      className={`shrink-0 whitespace-nowrap px-3 py-2 text-sm font-medium transition-colors ${
                        day.key === selectedDay.key
                          ? "border-b-2 border-primary text-foreground"
                          : "text-muted-foreground hover:text-foreground"
                      }`}
                    >
                      {formatDayShort(day.sample)}
                    </button>
                  ))}
                </div>
              )}
              <div
                id="day-panel"
                role={days.length > 1 ? "tabpanel" : undefined}
                aria-labelledby={days.length > 1 ? `day-tab-${selectedDay.key}` : undefined}
              >
                {days.length > 1 && (
                  <h3 className="mb-3 text-base font-medium">
                    {formatDayLong(selectedDay.sample)}
                  </h3>
                )}
                <ProgramGrid entries={selectedDay.entries} onSelect={setOpenEntry} />
              </div>
            </>
          )}
        </>
      )}

      <Sheet
        open={openEntry !== null}
        onClose={() => setOpenEntry(null)}
        title={openEntry?.talkTitle ?? ""}
      >
        {openEntry && <EntryDetails entry={openEntry} />}
      </Sheet>
    </div>
  );
}
