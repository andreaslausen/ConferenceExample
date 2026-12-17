import { useState, useEffect, type FormEvent } from "react";
import { useParams } from "react-router-dom";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout, Breadcrumbs } from "../shared/components/Layout";
import { ConfirmDialog } from "../shared/components/Dialog";
import { useToast } from "../shared/components/useToast";
import { apiErrorText } from "../shared/lib/apiError";
import {
  ROOM_MAX_CAPACITY,
  ROOM_MIN_CAPACITY,
  parseRoomCapacity,
  roomCapacityError,
} from "../shared/lib/validation";

type Room = components["schemas"]["GetConferenceRoomsDto"];
type ConferenceDetail = components["schemas"]["GetConferenceByIdDto"];
type ScheduleEntry = components["schemas"]["GetConferenceScheduleDto"];

const inputClass =
  "border-input bg-background focus-visible:ring-ring flex h-10 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50";

const primaryButtonClass =
  "bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-10 items-center rounded-md px-3 text-sm font-medium disabled:pointer-events-none disabled:opacity-50";

function capacityLabel(capacity: Room["capacity"]): string | null {
  return capacity == null ? null : `${Number(capacity)} Plätze`;
}

function scheduledLabel(count: number): string {
  return `${count} ${count === 1 ? "Talk" : "Talks"} eingeplant`;
}

export default function OrganizerRoomsPage() {
  const { id } = useParams<{ id: string }>();
  const { toast } = useToast();

  const [rooms, setRooms] = useState<Room[]>([]);
  const [conference, setConference] = useState<ConferenceDetail | null>(null);
  const [schedule, setSchedule] = useState<ScheduleEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [newName, setNewName] = useState("");
  const [newCapacity, setNewCapacity] = useState("");
  const [adding, setAdding] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<Room | null>(null);
  const [editId, setEditId] = useState<string | null>(null);
  const [editName, setEditName] = useState("");
  const [editCapacity, setEditCapacity] = useState("");
  const [saving, setSaving] = useState(false);

  const programPublished = conference?.status === "ProgramPublished";
  const newCapacityError = roomCapacityError(newCapacity);
  const editCapacityError = roomCapacityError(editCapacity);

  function scheduledTalks(room: Room): number {
    return schedule.filter((t) => t.roomId === room.id).length;
  }

  useEffect(() => {
    if (!id) return;
    Promise.all([
      apiClient.GET("/api/Conferences/{id}", { params: { path: { id } } }),
      apiClient.GET("/api/Conferences/{id}/rooms", { params: { path: { id } } }),
      apiClient.GET("/api/Conferences/{id}/schedule", { params: { path: { id } } }),
    ]).then(([conferenceRes, roomsRes, scheduleRes]) => {
      setConference(conferenceRes.data ?? null);
      setRooms(roomsRes.data ?? []);
      setSchedule(scheduleRes.data ?? []);
      setLoading(false);
    });
  }, [id]);

  async function handleAdd(e: FormEvent) {
    e.preventDefault();
    if (!id || !newName.trim() || newCapacityError) return;
    setAdding(true);
    const { data, error } = await apiClient.POST("/api/Conferences/{id}/rooms", {
      params: { path: { id } },
      body: { name: newName.trim(), capacity: parseRoomCapacity(newCapacity) },
    });
    setAdding(false);
    if (error || !data) {
      toast({
        title: "Raum konnte nicht angelegt werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setRooms((prev) => [
      ...prev,
      { id: data.roomId, name: data.name, capacity: data.capacity },
    ]);
    setNewName("");
    setNewCapacity("");
    toast({ title: `Raum „${data.name}" angelegt.` });
  }

  function startEdit(room: Room) {
    setEditId(room.id);
    setEditName(room.name);
    setEditCapacity(room.capacity == null ? "" : String(room.capacity));
  }

  async function handleSave(e: FormEvent, room: Room) {
    e.preventDefault();
    if (!id || !editName.trim() || editCapacityError) return;
    setSaving(true);
    const capacity = parseRoomCapacity(editCapacity);
    const { error } = await apiClient.PUT(
      "/api/Conferences/{conferenceId}/rooms/{roomId}",
      {
        params: { path: { conferenceId: id, roomId: room.id } },
        body: { name: editName.trim(), capacity },
      },
    );
    setSaving(false);
    if (error) {
      toast({
        title: "Raum konnte nicht gespeichert werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setRooms((prev) =>
      prev.map((r) =>
        r.id === room.id ? { ...r, name: editName.trim(), capacity } : r,
      ),
    );
    setEditId(null);
    toast({ title: `Raum „${editName.trim()}" gespeichert.` });
  }

  async function handleDelete(room: Room) {
    if (!id) return;
    const { error } = await apiClient.DELETE(
      "/api/Conferences/{conferenceId}/rooms/{roomId}",
      { params: { path: { conferenceId: id, roomId: room.id } } },
    );
    if (error) {
      toast({
        title: "Raum konnte nicht gelöscht werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setRooms((prev) => prev.filter((r) => r.id !== room.id));
    toast({ title: `Raum „${room.name}" gelöscht.` });
  }

  return (
    <PageLayout>
      <Breadcrumbs
        items={[
          { label: "Konferenzen", to: "/organizer/conferences" },
          { label: conference?.name ?? "Konferenz", to: `/organizer/conferences/${id}` },
          { label: "Räume" },
        ]}
      />
      <h1 className="mb-6 text-2xl font-semibold">Räume</h1>

      {loading ? (
        <div className="space-y-2">
          {Array.from({ length: 3 }).map((_, i) => (
            <Skeleton key={i} className="h-12 w-full" />
          ))}
        </div>
      ) : (
        <div className="max-w-lg space-y-4">
          {programPublished && (
            <div className="rounded-md bg-amber-50 dark:bg-amber-900/20 border border-amber-200 dark:border-amber-800 p-4">
              <p className="text-sm text-amber-800 dark:text-amber-200">
                Das Programm ist veröffentlicht, Räume lassen sich nicht mehr bearbeiten.
              </p>
            </div>
          )}

          {rooms.length === 0 ? (
            <p className="text-muted-foreground text-sm">Noch keine Räume angelegt.</p>
          ) : (
            <ul className="divide-y border-border rounded-lg border" role="list">
              {rooms.map((room) => {
                const inUse = scheduledTalks(room);
                const capacity = capacityLabel(room.capacity);

                if (editId === room.id) {
                  return (
                    <li key={room.id} className="px-4 py-3">
                      <form
                        onSubmit={(e) => handleSave(e, room)}
                        noValidate
                        className="flex flex-wrap gap-2"
                      >
                        <input
                          value={editName}
                          onChange={(e) => setEditName(e.target.value)}
                          required
                          disabled={inUse > 0}
                          title={
                            inUse > 0
                              ? "Der Raum hat eingeplante Talks und lässt sich nicht umbenennen."
                              : undefined
                          }
                          className={`${inputClass} min-w-0 flex-1`}
                          aria-label={`Name des Raums ${room.name}`}
                        />
                        <input
                          type="number"
                          min={ROOM_MIN_CAPACITY}
                          max={ROOM_MAX_CAPACITY}
                          value={editCapacity}
                          onChange={(e) => setEditCapacity(e.target.value)}
                          placeholder="Plätze"
                          aria-invalid={editCapacityError !== null}
                          aria-describedby={editCapacityError ? "edit-capacity-error" : undefined}
                          className={`${inputClass} w-28`}
                          aria-label={`Kapazität des Raums ${room.name}`}
                        />
                        <button
                          type="submit"
                          disabled={saving || !editName.trim() || editCapacityError !== null}
                          className={primaryButtonClass}
                        >
                          {saving ? "…" : "Speichern"}
                        </button>
                        <button
                          type="button"
                          onClick={() => setEditId(null)}
                          className="border-input hover:bg-accent inline-flex h-10 items-center rounded-md border px-3 text-sm"
                        >
                          Abbrechen
                        </button>
                        {editCapacityError && (
                          <p
                            id="edit-capacity-error"
                            role="alert"
                            className="text-destructive basis-full text-sm"
                          >
                            {editCapacityError}
                          </p>
                        )}
                      </form>
                    </li>
                  );
                }

                return (
                  <li key={room.id} className="px-4 py-3">
                    <div className="flex items-center justify-between gap-3">
                      <span className="text-sm">
                        {room.name}
                        {capacity && (
                          <span className="text-muted-foreground"> · {capacity}</span>
                        )}
                      </span>
                      <span className="flex shrink-0 gap-3">
                        <button
                          onClick={() => startEdit(room)}
                          disabled={programPublished}
                          aria-label={`Raum ${room.name} bearbeiten`}
                          className="hover:opacity-70 text-xs disabled:opacity-30 disabled:cursor-not-allowed"
                        >
                          Bearbeiten
                        </button>
                        <button
                          onClick={() => setDeleteTarget(room)}
                          disabled={inUse > 0}
                          aria-label={`Raum ${room.name} löschen`}
                          className="text-destructive hover:opacity-70 text-xs disabled:opacity-30 disabled:cursor-not-allowed"
                        >
                          Löschen
                        </button>
                      </span>
                    </div>
                    {inUse > 0 && (
                      <p className="text-muted-foreground mt-1 text-xs">
                        {scheduledLabel(inUse)}: Löschen und Umbenennen sind erst möglich, wenn sie
                        ausgeplant sind.
                      </p>
                    )}
                  </li>
                );
              })}
            </ul>
          )}

          <form onSubmit={handleAdd} noValidate className="flex flex-wrap gap-2">
            <input
              value={newName}
              onChange={(e) => setNewName(e.target.value)}
              placeholder="Neuer Raum…"
              required
              className={`${inputClass} min-w-0 flex-1`}
              aria-label="Name des neuen Raums"
            />
            <input
              type="number"
              min={ROOM_MIN_CAPACITY}
              max={ROOM_MAX_CAPACITY}
              value={newCapacity}
              onChange={(e) => setNewCapacity(e.target.value)}
              placeholder="Plätze"
              aria-invalid={newCapacityError !== null}
              aria-describedby={newCapacityError ? "capacity-error" : undefined}
              className={`${inputClass} w-28`}
              aria-label="Kapazität des neuen Raums"
            />
            <button
              type="submit"
              disabled={adding || !newName.trim() || newCapacityError !== null}
              className={primaryButtonClass}
            >
              {adding ? "…" : "Hinzufügen"}
            </button>
            {newCapacityError && (
              <p id="capacity-error" role="alert" className="text-destructive basis-full text-sm">
                {newCapacityError}
              </p>
            )}
          </form>
        </div>
      )}

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        title={`Raum „${deleteTarget?.name}" löschen?`}
        description="Diese Aktion kann nicht rückgängig gemacht werden."
        onConfirm={() => deleteTarget && handleDelete(deleteTarget)}
        confirmLabel="Löschen"
        variant="destructive"
      />
    </PageLayout>
  );
}
