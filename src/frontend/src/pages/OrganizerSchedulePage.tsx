import { useState, useEffect, type FormEvent } from "react";
import { useParams } from "react-router-dom";
import {
  DndContext,
  DragOverlay,
  PointerSensor,
  useSensor,
  useSensors,
  type DragStartEvent,
  type DragEndEvent,
} from "@dnd-kit/core";
import { useDraggable, useDroppable } from "@dnd-kit/core";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout, Breadcrumbs } from "../shared/components/Layout";
import { useConferenceName } from "../shared/lib/useConferenceName";
import { useToast } from "../shared/components/useToast";
import { apiErrorText } from "../shared/lib/apiError";
import { toConferenceDay } from "../shared/lib/conferenceFormat";

type ScheduledTalk = components["schemas"]["GetConferenceScheduleDto"];
type Room = components["schemas"]["GetConferenceRoomsDto"];
type ConferenceTimeSlot = components["schemas"]["GetConferenceTimeSlotsDto"];

interface TimeSlot {
  key: string;
  start: string;
  end: string;
  /** Set when the slot exists as a conference time slot (and can be removed). */
  timeSlotId?: string;
}

const DEFAULT_START = "09:00";
const DEFAULT_END = "10:00";

function formatTime(iso: string): string {
  return new Intl.DateTimeFormat("de-DE", {
    hour: "2-digit",
    minute: "2-digit",
  }).format(new Date(iso));
}

function formatDay(iso: string): string {
  return new Intl.DateTimeFormat("de-DE", {
    weekday: "short",
    day: "2-digit",
    month: "2-digit",
  }).format(new Date(iso));
}

/** `YYYY-MM-DD` of the given instant in local time, as expected by `<input type="date">`. */
function toDateInputValue(iso: string | null | undefined): string | undefined {
  if (!iso) return undefined;
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

/** `HH:MM` of the given minutes since midnight (clamped to the day). */
function toTimeInputValue(minutes: number): string {
  const clamped = Math.min(Math.max(minutes, 0), 23 * 60 + 59);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${pad(Math.floor(clamped / 60))}:${pad(clamped % 60)}`;
}

/** Minutes since local midnight of the given instant. */
function toTimeOfDay(iso: string): number {
  const d = new Date(iso);
  return d.getHours() * 60 + d.getMinutes();
}

function minutesBetween(startIso: string, endIso: string): number {
  return Math.round((new Date(endIso).getTime() - new Date(startIso).getTime()) / 60000);
}

function toMinutes(time: string): number {
  const [h, m] = time.split(":").map(Number);
  return h * 60 + m;
}

/** Slots are identified by their instants, not by the string form the server happened to use. */
function slotKey(start: string, end: string): string {
  return `${new Date(start).getTime()}|${new Date(end).getTime()}`;
}

/**
 * The grid rows: the conference's own time slots plus the slots talks have been scheduled into
 * (which may predate or differ from the defined slots).
 */
function buildTimeSlots(
  timeSlots: ConferenceTimeSlot[],
  talks: ScheduledTalk[],
): TimeSlot[] {
  const map = new Map<string, TimeSlot>();
  for (const s of timeSlots) {
    const key = slotKey(s.start, s.end);
    map.set(key, { key, start: s.start, end: s.end, timeSlotId: s.id });
  }
  for (const t of talks) {
    if (t.slotStart && t.slotEnd) {
      const key = slotKey(t.slotStart, t.slotEnd);
      if (!map.has(key)) {
        map.set(key, { key, start: t.slotStart, end: t.slotEnd });
      }
    }
  }
  return [...map.values()].sort(
    (a, b) => new Date(a.start).getTime() - new Date(b.start).getTime(),
  );
}

function buildLookup(talks: ScheduledTalk[]): Map<string, ScheduledTalk> {
  const m = new Map<string, ScheduledTalk>();
  for (const t of talks) {
    if (t.slotStart && t.slotEnd && t.roomId) {
      m.set(`${slotKey(t.slotStart, t.slotEnd)}|${t.roomId}`, t);
    }
  }
  return m;
}

/* ── Draggable Talk Card ─────────────────────────────────────── */
function TalkCard({ talk, isDragging = false }: { talk: ScheduledTalk; isDragging?: boolean }) {
  const STATUS_LABELS: Record<string, string> = {
    Pending: "Ausstehend",
    Accepted: "Angenommen",
    Rejected: "Abgelehnt",
    Waitlisted: "Warteliste",
  };
  return (
    <div
      className={`rounded-md border p-2 text-xs ${
        isDragging ? "opacity-50" : "bg-card border-border"
      }`}
    >
      <p className="font-medium leading-tight">{talk.title}</p>
      {!isDragging && (
        <p className="text-muted-foreground mt-0.5">
          {STATUS_LABELS[talk.status] ?? talk.status}
        </p>
      )}
    </div>
  );
}

/* ── Draggable sidebar item ──────────────────────────────────── */
function DraggableTalk({
  talk,
  locked,
  onUnschedule,
}: {
  talk: ScheduledTalk;
  locked: boolean;
  onUnschedule?: (talk: ScheduledTalk) => void;
}) {
  // Only accepted talks can be planned; a talk rejected after it was scheduled stays where it is.
  // Once the program is published, nothing moves any more.
  const movable = talk.status === "Accepted" && !locked;
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({
    id: talk.id,
    data: { talk },
    disabled: !movable,
  });
  return (
    <div
      ref={setNodeRef}
      {...listeners}
      {...attributes}
      className={`${movable ? "cursor-grab active:cursor-grabbing" : ""} ${isDragging ? "opacity-40" : ""}`}
      role="button"
      aria-label={`Talk ${talk.title} verschieben`}
      aria-disabled={!movable}
    >
      <TalkCard talk={talk} />
      {onUnschedule && talk.slotStart && !locked && (
        <button
          type="button"
          // Keeps the click from being taken for the start of a drag.
          onPointerDown={(e) => e.stopPropagation()}
          onClick={() => onUnschedule(talk)}
          aria-label={`Talk ${talk.title} ausplanen`}
          className="text-destructive mt-1 text-xs hover:opacity-70"
        >
          Ausplanen
        </button>
      )}
    </div>
  );
}

/* ── Drop Cell ───────────────────────────────────────────────── */
function DropCell({
  slot,
  room,
  existing,
  locked,
  onUnschedule,
}: {
  slot: TimeSlot;
  room: Room;
  existing: ScheduledTalk | undefined;
  locked: boolean;
  onUnschedule: (talk: ScheduledTalk) => void;
}) {
  const dropId = `${slot.key}|${room.id}`;
  const { setNodeRef, isOver } = useDroppable({ id: dropId, data: { slot, room } });

  return (
    <td
      ref={setNodeRef}
      className={`min-w-[140px] border-border border p-1 align-top transition-colors ${
        isOver ? "bg-primary/10" : "bg-background"
      }`}
    >
      {existing ? (
        <DraggableTalk talk={existing} locked={locked} onUnschedule={onUnschedule} />
      ) : (
        <div className="min-h-[3.5rem]" />
      )}
    </td>
  );
}

/* ── Drop zone for talks that are taken out of the schedule ───── */
const UNSCHEDULED_DROP_ID = "unscheduled";

function UnscheduledZone({ talks, locked }: { talks: ScheduledTalk[]; locked: boolean }) {
  const { setNodeRef, isOver } = useDroppable({
    id: UNSCHEDULED_DROP_ID,
    data: { unschedule: true },
  });
  return (
    <aside
      ref={setNodeRef}
      className={`w-48 shrink-0 self-start rounded-md p-2 transition-colors ${
        isOver ? "bg-primary/10" : ""
      }`}
    >
      <p className="text-muted-foreground mb-2 text-xs font-medium uppercase tracking-wide">
        Nicht eingeplant
      </p>
      <div className="min-h-[3.5rem] space-y-2">
        {talks.map((t) => (
          <DraggableTalk key={t.id} talk={t} locked={locked} />
        ))}
      </div>
    </aside>
  );
}

export default function OrganizerSchedulePage() {
  const { id } = useParams<{ id: string }>();
  const conferenceName = useConferenceName(id);
  const { toast } = useToast();

  const [rooms, setRooms] = useState<Room[]>([]);
  const [talks, setTalks] = useState<ScheduledTalk[]>([]);
  const [timeSlots, setTimeSlots] = useState<ConferenceTimeSlot[]>([]);
  const [conferenceStart, setConferenceStart] = useState<string | null>(null);
  const [conferenceEnd, setConferenceEnd] = useState<string | null>(null);
  const [programPublished, setProgramPublished] = useState(false);
  const [slotDay, setSlotDay] = useState("");
  const [slotFrom, setSlotFrom] = useState(DEFAULT_START);
  const [slotTo, setSlotTo] = useState(DEFAULT_END);
  const [addingSlot, setAddingSlot] = useState(false);
  const [loading, setLoading] = useState(true);
  const [activeTalk, setActiveTalk] = useState<ScheduledTalk | null>(null);

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 5 } }),
  );

  useEffect(() => {
    if (!id) return;
    let cancelled = false;
    Promise.all([
      apiClient.GET("/api/Conferences/{id}/rooms", { params: { path: { id } } }),
      apiClient.GET("/api/Conferences/{id}/schedule", { params: { path: { id } } }),
      apiClient.GET("/api/Conferences/{id}/time-slots", { params: { path: { id } } }),
      apiClient.GET("/api/Conferences/{id}", { params: { path: { id } } }),
    ]).then(([roomsRes, talksRes, slotsRes, conferenceRes]) => {
      if (cancelled) return;
      setRooms(roomsRes.data ?? []);
      setTalks(talksRes.data ?? []);
      setTimeSlots(slotsRes.data ?? []);
      setConferenceStart(conferenceRes.data?.startDate ?? null);
      setConferenceEnd(conferenceRes.data?.endDate ?? null);
      setProgramPublished(conferenceRes.data?.status === "ProgramPublished");
      setSlotDay(toConferenceDay(conferenceRes.data?.startDate));
      const last = [...(slotsRes.data ?? [])].sort(
        (a, b) => new Date(a.end).getTime() - new Date(b.end).getTime(),
      ).at(-1);
      if (last) {
        // Continue after the last slot, with the same length.
        const from = toTimeOfDay(last.end);
        const length = minutesBetween(last.start, last.end);
        setSlotDay(toDateInputValue(last.end) ?? "");
        setSlotFrom(toTimeInputValue(from));
        setSlotTo(toTimeInputValue(from + length));
      }
      setLoading(false);
    });
    return () => {
      cancelled = true;
    };
  }, [id]);

  function handleDragStart(event: DragStartEvent) {
    const talk = talks.find((t) => t.id === event.active.id);
    setActiveTalk(talk ?? null);
  }

  async function handleDragEnd(event: DragEndEvent) {
    setActiveTalk(null);
    const { active, over } = event;
    if (!over || !id) return;

    const talk = talks.find((t) => t.id === active.id);
    if (!talk) return;

    const dropData = over.data.current as
      | { slot: TimeSlot; room: Room }
      | { unschedule: true }
      | undefined;
    if (!dropData) return;

    if ("unschedule" in dropData) {
      if (talk.slotStart) await handleUnschedule(talk);
      return;
    }

    const { slot, room } = dropData;

    const prevSlotStart = talk.slotStart;
    const prevSlotEnd = talk.slotEnd;
    const prevRoomId = talk.roomId;
    const prevRoomName = talk.roomName;

    const slotChanged =
      !talk.slotStart ||
      !talk.slotEnd ||
      slotKey(talk.slotStart, talk.slotEnd) !== slot.key;
    const roomChanged = talk.roomId !== room.id;

    if (!slotChanged && !roomChanged) return;

    // Optimistic update
    setTalks((prev) =>
      prev.map((t) =>
        t.id === talk.id
          ? { ...t, slotStart: slot.start, slotEnd: slot.end, roomId: room.id, roomName: room.name }
          : t,
      ),
    );

    // A new time and a new room are sent together, so the backend checks the final position
    // and not a half-moved talk.
    const { error } = slotChanged
      ? await apiClient.PUT("/api/Conferences/{conferenceId}/talks/{talkId}/schedule", {
          params: { path: { conferenceId: id, talkId: talk.id } },
          body: {
            start: slot.start,
            end: slot.end,
            roomId: roomChanged ? room.id : undefined,
          },
        })
      : await apiClient.PUT("/api/Conferences/{conferenceId}/talks/{talkId}/room", {
          params: { path: { conferenceId: id, talkId: talk.id } },
          body: { roomId: room.id },
        });

    if (error) {
      // Roll back
      setTalks((prev) =>
        prev.map((t) =>
          t.id === talk.id
            ? {
                ...t,
                slotStart: prevSlotStart,
                slotEnd: prevSlotEnd,
                roomId: prevRoomId,
                roomName: prevRoomName,
              }
            : t,
        ),
      );
      toast({
        title: "Einplanen fehlgeschlagen.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    toast({ title: "Talk eingeplant." });
  }

  async function handleUnschedule(talk: ScheduledTalk) {
    if (!id) return;
    const previous = talk;

    // Optimistic update
    setTalks((prev) =>
      prev.map((t) =>
        t.id === talk.id
          ? { ...t, slotStart: null, slotEnd: null, roomId: null, roomName: null }
          : t,
      ),
    );

    const { error } = await apiClient.DELETE(
      "/api/Conferences/{conferenceId}/talks/{talkId}/schedule",
      { params: { path: { conferenceId: id, talkId: talk.id } } },
    );

    if (error) {
      // Roll back
      setTalks((prev) => prev.map((t) => (t.id === talk.id ? previous : t)));
      toast({
        title: "Ausplanen fehlgeschlagen.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    toast({ title: "Talk ausgeplant." });
  }

  async function handleAddSlot(e: FormEvent) {
    e.preventDefault();
    if (!id || !slotDay) return;
    const start = new Date(`${slotDay}T${slotFrom}`).toISOString();
    const end = new Date(`${slotDay}T${slotTo}`).toISOString();
    setAddingSlot(true);
    const { data, error } = await apiClient.POST("/api/Conferences/{id}/time-slots", {
      params: { path: { id } },
      body: { start, end },
    });
    setAddingSlot(false);
    if (error || !data) {
      toast({
        title: "Zeitslot konnte nicht angelegt werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setTimeSlots((prev) => [
      ...prev,
      { id: data.timeSlotId, start: data.start, end: data.end },
    ]);
    // Next slot follows directly after the one just added, with the same length.
    const length = toMinutes(slotTo) - toMinutes(slotFrom);
    setSlotFrom(slotTo);
    setSlotTo(toTimeInputValue(toMinutes(slotTo) + length));
    toast({ title: "Zeitslot angelegt." });
  }

  async function handleRemoveSlot(slot: TimeSlot) {
    if (!id || !slot.timeSlotId) return;
    const { error } = await apiClient.DELETE(
      "/api/Conferences/{conferenceId}/time-slots/{timeSlotId}",
      { params: { path: { conferenceId: id, timeSlotId: slot.timeSlotId } } },
    );
    if (error) {
      toast({
        title: "Zeitslot konnte nicht entfernt werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setTimeSlots((prev) => prev.filter((s) => s.id !== slot.timeSlotId));
    toast({ title: "Zeitslot entfernt." });
  }

  const slots = buildTimeSlots(timeSlots, talks);
  const lookup = buildLookup(talks);
  const unscheduled = talks.filter((t) => !t.slotStart && t.status === "Accepted");
  const hasScheduledTalks = talks.some((t) => t.slotStart);
  const slotEndsAfterStart = slotFrom !== "" && slotTo !== "" && slotTo > slotFrom;
  const slotAlreadyExists =
    slotDay !== "" &&
    slotEndsAfterStart &&
    slots.some(
      (s) =>
        s.key ===
        slotKey(
          new Date(`${slotDay}T${slotFrom}`).toISOString(),
          new Date(`${slotDay}T${slotTo}`).toISOString(),
        ),
    );

  if (loading) {
    return (
      <PageLayout>
        <Skeleton className="mb-4 h-8 w-48" />
        <div className="flex gap-4">
          <Skeleton className="h-64 w-48 shrink-0" />
          <Skeleton className="h-64 flex-1" />
        </div>
      </PageLayout>
    );
  }

  return (
    <PageLayout>
      <Breadcrumbs
        items={[
          { label: "Konferenzen", to: "/organizer/conferences" },
          { label: conferenceName, to: `/organizer/conferences/${id}` },
          { label: "Zeitplan" },
        ]}
      />
      <h1 className="mb-6 text-2xl font-semibold">Zeitplan-Editor</h1>

      {programPublished && (
        <p className="text-muted-foreground mb-4 text-sm">
          Das Programm ist veröffentlicht. Talks lassen sich nicht mehr verschieben oder ausplanen.
        </p>
      )}

      {rooms.length === 0 && (
        <p className="text-muted-foreground mb-4 text-sm">
          Es sind noch keine Räume angelegt. Lege zuerst{" "}
          <a
            href={`/organizer/conferences/${id}/rooms`}
            className="text-primary underline"
          >
            Räume
          </a>{" "}
          an.
        </p>
      )}

      {unscheduled.length === 0 && !hasScheduledTalks && rooms.length > 0 && (
        <p className="text-muted-foreground mb-4 text-sm">
          Noch keine angenommenen Talks zum Einplanen.
        </p>
      )}

      <form
        onSubmit={handleAddSlot}
        className="mb-6 flex flex-wrap items-end gap-3"
        aria-label="Zeitslot hinzufügen"
      >
        <div className="space-y-1">
          <label htmlFor="slot-day" className="text-xs font-medium">
            Tag
          </label>
          <input
            id="slot-day"
            type="date"
            value={slotDay}
            min={toConferenceDay(conferenceStart) || undefined}
            max={toConferenceDay(conferenceEnd) || undefined}
            onChange={(e) => setSlotDay(e.target.value)}
            required
            className="border-input bg-background focus-visible:ring-ring flex h-10 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none"
          />
        </div>
        <div className="space-y-1">
          <label htmlFor="slot-from" className="text-xs font-medium">
            Von
          </label>
          <input
            id="slot-from"
            type="time"
            value={slotFrom}
            onChange={(e) => setSlotFrom(e.target.value)}
            required
            className="border-input bg-background focus-visible:ring-ring flex h-10 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none"
          />
        </div>
        <div className="space-y-1">
          <label htmlFor="slot-to" className="text-xs font-medium">
            Bis
          </label>
          <input
            id="slot-to"
            type="time"
            value={slotTo}
            min={slotFrom}
            onChange={(e) => setSlotTo(e.target.value)}
            required
            className="border-input bg-background focus-visible:ring-ring flex h-10 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none"
          />
        </div>
        <button
          type="submit"
          disabled={addingSlot || !slotDay || !slotEndsAfterStart || slotAlreadyExists}
          className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-10 items-center rounded-md px-3 text-sm font-medium disabled:pointer-events-none disabled:opacity-50"
        >
          {addingSlot ? "…" : "Zeitslot hinzufügen"}
        </button>
        {slotFrom !== "" && slotTo !== "" && !slotEndsAfterStart && (
          <p className="text-destructive w-full text-xs">
            Das Ende muss nach dem Beginn liegen.
          </p>
        )}
        {slotAlreadyExists && (
          <p className="text-destructive w-full text-xs">Diesen Zeitslot gibt es bereits.</p>
        )}
      </form>

      <DndContext
        sensors={sensors}
        onDragStart={handleDragStart}
        onDragEnd={handleDragEnd}
      >
        <div className="flex gap-4">
          {/* Sidebar: unscheduled accepted talks, also the target for taking a talk out again */}
          {(unscheduled.length > 0 || hasScheduledTalks) && (
            <UnscheduledZone talks={unscheduled} locked={programPublished} />
          )}

          {/* Grid */}
          {rooms.length > 0 && slots.length > 0 && (
            <div className="flex-1 overflow-x-auto">
              <table className="border-collapse text-sm">
                <thead>
                  <tr>
                    <th className="border-border w-24 border bg-muted/50 px-2 py-2 text-left text-xs font-medium">
                      Zeit
                    </th>
                    {rooms.map((room) => (
                      <th
                        key={room.id}
                        className="border-border min-w-[140px] border bg-muted/50 px-2 py-2 text-left text-xs font-medium"
                      >
                        {room.name}
                        {room.capacity != null && (
                          <span className="text-muted-foreground font-normal">
                            {" "}
                            · {Number(room.capacity)} Plätze
                          </span>
                        )}
                      </th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {slots.map((slot) => (
                    <tr key={slot.key}>
                      <td className="border-border w-24 border px-2 py-2 align-top text-xs text-muted-foreground">
                        <div>{formatDay(slot.start)}</div>
                        <div>{formatTime(slot.start)}</div>
                        <div>{formatTime(slot.end)}</div>
                        {slot.timeSlotId &&
                          !talks.some(
                            (t) =>
                              t.slotStart &&
                              t.slotEnd &&
                              slotKey(t.slotStart, t.slotEnd) === slot.key,
                          ) && (
                            <button
                              type="button"
                              onClick={() => handleRemoveSlot(slot)}
                              aria-label={`Zeitslot ${formatTime(slot.start)}–${formatTime(slot.end)} entfernen`}
                              className="text-destructive mt-1 text-xs hover:opacity-70"
                            >
                              Entfernen
                            </button>
                          )}
                      </td>
                      {rooms.map((room) => {
                        const cellKey = `${slot.key}|${room.id}`;
                        const existing = lookup.get(cellKey);
                        return (
                          <DropCell
                            key={room.id}
                            slot={slot}
                            room={room}
                            existing={existing}
                            locked={programPublished}
                            onUnschedule={handleUnschedule}
                          />
                        );
                      })}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <DragOverlay>
          {activeTalk && <TalkCard talk={activeTalk} isDragging />}
        </DragOverlay>
      </DndContext>
    </PageLayout>
  );
}
