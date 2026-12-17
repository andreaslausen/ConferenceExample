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
  TALK_TYPE_MAX_MINUTES,
  TALK_TYPE_MIN_MINUTES,
  talkTypeDurationError,
} from "../shared/lib/validation";

type TalkType = components["schemas"]["GetConferenceTalkTypesDto"];
type ConferenceDetail = components["schemas"]["GetConferenceByIdDto"];

export default function OrganizerTalkTypesPage() {
  const { id } = useParams<{ id: string }>();
  const { toast } = useToast();

  const [talkTypes, setTalkTypes] = useState<TalkType[]>([]);
  const [conference, setConference] = useState<ConferenceDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [newName, setNewName] = useState("");
  const [newDuration, setNewDuration] = useState(45);
  const [adding, setAdding] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<TalkType | null>(null);
  const [editId, setEditId] = useState<string | null>(null);
  const [editName, setEditName] = useState("");
  const [editDuration, setEditDuration] = useState(45);
  const [saving, setSaving] = useState(false);

  // Check if conference is editable (only Draft status allows editing talk types)
  const isEditable = conference?.status === "Draft";
  const durationError = talkTypeDurationError(newDuration);
  const editDurationError = talkTypeDurationError(editDuration);
  const lockedReason =
    "Talk-Typen lassen sich nur ändern, solange die Konferenz im Status „Entwurf“ ist.";

  useEffect(() => {
    if (!id) return;

    // Fetch conference details to get status
    Promise.all([
      apiClient.GET("/api/Conferences/{id}", { params: { path: { id } } }),
      apiClient.GET("/api/Conferences/{id}/talk-types", { params: { path: { id } } }),
    ]).then(([conferenceRes, talkTypesRes]) => {
      setConference(conferenceRes.data ?? null);
      setTalkTypes(talkTypesRes.data ?? []);
      setLoading(false);
    });
  }, [id]);

  async function handleAdd(e: FormEvent) {
    e.preventDefault();
    if (!id || !newName.trim() || durationError) return;
    setAdding(true);
    const { data, error } = await apiClient.POST(
      "/api/Conferences/{id}/talk-types",
      {
        params: { path: { id } },
        body: { name: newName.trim(), durationInMinutes: Number(newDuration) },
      },
    );
    setAdding(false);
    if (error || !data) {
      toast({
        title: "Talk-Typ konnte nicht angelegt werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setTalkTypes((prev) => [
      ...prev,
      { id: data.talkTypeId, name: data.name, durationInMinutes: data.durationInMinutes },
    ]);
    setNewName("");
    setNewDuration(45);
    toast({ title: `Talk-Typ „${data.name}" angelegt.` });
  }

  function startEdit(tt: TalkType) {
    setEditId(tt.id);
    setEditName(tt.name);
    setEditDuration(Number(tt.durationInMinutes));
  }

  async function handleSave(e: FormEvent, tt: TalkType) {
    e.preventDefault();
    if (!id || !editName.trim() || editDurationError) return;
    setSaving(true);
    const durationInMinutes = Number(editDuration);
    const { error } = await apiClient.PUT(
      "/api/Conferences/{conferenceId}/talk-types/{talkTypeId}",
      {
        params: { path: { conferenceId: id, talkTypeId: tt.id } },
        body: { name: editName.trim(), durationInMinutes },
      },
    );
    setSaving(false);
    if (error) {
      toast({
        title: "Talk-Typ konnte nicht gespeichert werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setTalkTypes((prev) =>
      prev.map((t) =>
        t.id === tt.id ? { ...t, name: editName.trim(), durationInMinutes } : t,
      ),
    );
    setEditId(null);
    toast({ title: `Talk-Typ „${editName.trim()}" gespeichert.` });
  }

  async function handleDelete(tt: TalkType) {
    if (!id) return;
    const { error } = await apiClient.DELETE(
      "/api/Conferences/{conferenceId}/talk-types/{talkTypeId}",
      { params: { path: { conferenceId: id, talkTypeId: tt.id } } },
    );
    if (error) {
      toast({
        title: "Talk-Typ konnte nicht gelöscht werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }
    setTalkTypes((prev) => prev.filter((t) => t.id !== tt.id));
    toast({ title: `Talk-Typ „${tt.name}" gelöscht.` });
  }

  return (
    <PageLayout>
      <Breadcrumbs
        items={[
          { label: "Konferenzen", to: "/organizer/conferences" },
          { label: conference?.name ?? "Konferenz", to: `/organizer/conferences/${id}` },
          { label: "Talk-Typen" },
        ]}
      />
      <h1 className="mb-6 text-2xl font-semibold">Talk-Typen</h1>

      {loading ? (
        <div className="space-y-2">
          {Array.from({ length: 3 }).map((_, i) => (
            <Skeleton key={i} className="h-12 w-full" />
          ))}
        </div>
      ) : (
        <div className="max-w-lg space-y-4">
          {!isEditable && (
            <div className="rounded-md bg-amber-50 dark:bg-amber-900/20 border border-amber-200 dark:border-amber-800 p-4">
              <p className="text-sm text-amber-800 dark:text-amber-200">
                Talk-Typen können nur bearbeitet werden, solange die Konferenz im Status „Entwurf" ist.
              </p>
            </div>
          )}

          {talkTypes.length === 0 ? (
            <p className="text-muted-foreground text-sm">
              Noch keine Talk-Typen definiert.
            </p>
          ) : (
            <ul className="divide-y border-border rounded-lg border" role="list">
              {talkTypes.map((tt) =>
                editId === tt.id ? (
                  <li key={tt.id} className="px-4 py-3">
                    <form
                      onSubmit={(e) => handleSave(e, tt)}
                      noValidate
                      className="flex flex-wrap gap-2"
                    >
                      <input
                        value={editName}
                        onChange={(e) => setEditName(e.target.value)}
                        required
                        className="border-input bg-background focus-visible:ring-ring flex h-10 min-w-0 flex-1 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none"
                        aria-label={`Name des Talk-Typs ${tt.name}`}
                      />
                      <input
                        type="number"
                        min={TALK_TYPE_MIN_MINUTES}
                        max={TALK_TYPE_MAX_MINUTES}
                        value={editDuration}
                        onChange={(e) => setEditDuration(Number(e.target.value))}
                        required
                        aria-invalid={editDurationError !== null}
                        aria-describedby={editDurationError ? "edit-duration-error" : undefined}
                        className="border-input bg-background focus-visible:ring-ring flex h-10 w-24 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none"
                        aria-label={`Dauer des Talk-Typs ${tt.name} in Minuten`}
                      />
                      <button
                        type="submit"
                        disabled={saving || !editName.trim() || editDurationError !== null}
                        className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-10 items-center rounded-md px-3 text-sm font-medium disabled:pointer-events-none disabled:opacity-50"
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
                      {editDurationError && (
                        <p
                          id="edit-duration-error"
                          role="alert"
                          className="text-destructive basis-full text-sm"
                        >
                          {editDurationError}
                        </p>
                      )}
                    </form>
                  </li>
                ) : (
                  <li
                    key={tt.id}
                    className="flex items-center justify-between px-4 py-3"
                  >
                    <span className="text-sm">{tt.name} — {tt.durationInMinutes} Min.</span>
                    <span className="flex gap-3">
                      <button
                        onClick={() => startEdit(tt)}
                        disabled={!isEditable}
                        title={isEditable ? undefined : lockedReason}
                        aria-label={`Talk-Typ ${tt.name} bearbeiten`}
                        className="hover:opacity-70 text-xs disabled:opacity-30 disabled:cursor-not-allowed"
                      >
                        Bearbeiten
                      </button>
                      <button
                        onClick={() => setDeleteTarget(tt)}
                        disabled={!isEditable}
                        title={isEditable ? undefined : lockedReason}
                        aria-label={`Talk-Typ ${tt.name} löschen`}
                        className="text-destructive hover:opacity-70 text-xs disabled:opacity-30 disabled:cursor-not-allowed"
                      >
                        Löschen
                      </button>
                    </span>
                  </li>
                ),
              )}
            </ul>
          )}

          <form onSubmit={handleAdd} noValidate className="flex flex-wrap gap-2">
            <input
              value={newName}
              onChange={(e) => setNewName(e.target.value)}
              placeholder="z. B. Keynote, Workshop…"
              required
              disabled={!isEditable}
              className="border-input bg-background focus-visible:ring-ring flex h-10 flex-1 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none disabled:opacity-50 disabled:cursor-not-allowed"
              aria-label="Name des neuen Talk-Typs"
            />
            <input
              type="number"
              min={TALK_TYPE_MIN_MINUTES}
              max={TALK_TYPE_MAX_MINUTES}
              value={newDuration}
              onChange={(e) => setNewDuration(Number(e.target.value))}
              required
              disabled={!isEditable}
              aria-invalid={durationError !== null}
              aria-describedby={durationError ? "duration-error" : undefined}
              className="border-input bg-background focus-visible:ring-ring flex h-10 w-24 rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none disabled:opacity-50 disabled:cursor-not-allowed"
              aria-label="Dauer in Minuten"
            />
            <button
              type="submit"
              disabled={adding || !newName.trim() || !isEditable || durationError !== null}
              className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-10 items-center rounded-md px-3 text-sm font-medium disabled:pointer-events-none disabled:opacity-50"
            >
              {adding ? "…" : "Hinzufügen"}
            </button>
            {durationError && isEditable && (
              <p id="duration-error" role="alert" className="text-destructive basis-full text-sm">
                {durationError}
              </p>
            )}
          </form>
        </div>
      )}

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        title={`Talk-Typ „${deleteTarget?.name}" löschen?`}
        description="Diese Aktion kann nicht rückgängig gemacht werden."
        onConfirm={() => deleteTarget && handleDelete(deleteTarget)}
        confirmLabel="Löschen"
        variant="destructive"
      />
    </PageLayout>
  );
}
