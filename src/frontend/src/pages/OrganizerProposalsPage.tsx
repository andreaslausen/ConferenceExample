import { useState, useEffect } from "react";
import { useParams } from "react-router-dom";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout, Breadcrumbs } from "../shared/components/Layout";
import { useConferenceName } from "../shared/lib/useConferenceName";
import { ConfirmDialog, Sheet } from "../shared/components/Dialog";
import { useToast } from "../shared/components/useToast";
import {
  DECISION_REASON_MAX_LENGTH,
  decisionReasonError,
  problemDetail,
} from "../shared/lib/validation";

type Talk = components["schemas"]["GetConferenceTalksDto"];

const PAGE_SIZE = 15;

type StatusFilter = "All" | "Submitted" | "Accepted" | "Rejected";

const STATUS_LABELS: Record<string, string> = {
  Submitted: "Ausstehend",
  Accepted: "Angenommen",
  Rejected: "Abgelehnt",
};

const STATUS_COLORS: Record<string, string> = {
  Submitted: "bg-muted text-muted-foreground",
  Accepted: "bg-primary/10 text-primary",
  Rejected: "bg-destructive/10 text-destructive",
};

function StatusBadge({ status }: { status: string }) {
  return (
    <span
      className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${STATUS_COLORS[status] ?? "bg-muted text-muted-foreground"}`}
    >
      {STATUS_LABELS[status] ?? status}
    </span>
  );
}

function speakerNames(talk: Talk): string {
  return [talk.speakerName, ...talk.coSpeakers.map((c) => c.speakerName)].join(", ");
}

export default function OrganizerProposalsPage() {
  const { id } = useParams<{ id: string }>();
  const conferenceName = useConferenceName(id);
  const { toast } = useToast();

  const [talks, setTalks] = useState<Talk[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [filter, setFilter] = useState<StatusFilter>("All");
  const [loading, setLoading] = useState(true);
  const [selectedTalk, setSelectedTalk] = useState<Talk | null>(null);
  const [actionLoading, setActionLoading] = useState<string | null>(null);
  const [programPublished, setProgramPublished] = useState(false);
  const [rejectTarget, setRejectTarget] = useState<Talk | null>(null);
  const [rejectReason, setRejectReason] = useState("");
  const [reacceptTarget, setReacceptTarget] = useState<Talk | null>(null);

  useEffect(() => {
    if (!id) return;
    let cancelled = false;
    apiClient
      .GET("/api/Conferences/{id}", { params: { path: { id } } })
      .then(({ data }) => {
        if (!cancelled) setProgramPublished(data?.status === "ProgramPublished");
      });
    return () => {
      cancelled = true;
    };
  }, [id]);

  // Reset to the loading state during render when the query changes (not inside the effect).
  const requestKey = `${id}:${page}`;
  const [loadedKey, setLoadedKey] = useState(requestKey);
  if (loadedKey !== requestKey) {
    setLoadedKey(requestKey);
    setLoading(true);
  }

  useEffect(() => {
    if (!id) return;
    let cancelled = false;
    apiClient
      .GET("/api/Conferences/{id}/talks", {
        params: { query: { page, pageSize: PAGE_SIZE }, path: { id } },
      })
      .then(({ data }) => {
        if (cancelled) return;
        setTalks(data?.items ?? []);
        setTotalCount(Number(data?.totalCount ?? 0));
        setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [id, page]);

  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

  const filtered =
    filter === "All" ? talks : talks.filter((t) => t.status === filter);

  // Rejecting always asks first, with an optional reason; accepting only asks when it takes a
  // rejection back.
  function askToReject(talk: Talk) {
    setRejectReason("");
    setRejectTarget(talk);
  }

  function askToAccept(talk: Talk) {
    if (talk.status === "Rejected") {
      setReacceptTarget(talk);
    } else {
      void accept(talk);
    }
  }

  async function accept(talk: Talk) {
    if (!id) return;
    setActionLoading(talk.id);
    const { error } = await apiClient.PUT(
      "/api/Conferences/{conferenceId}/talks/{talkId}/accept",
      { params: { path: { conferenceId: id, talkId: talk.id } } },
    );
    setActionLoading(null);
    if (error) {
      toast({
        title: "Annehmen fehlgeschlagen.",
        description: problemDetail(error),
        variant: "destructive",
      });
      return;
    }
    setTalks((prev) =>
      prev.map((t) =>
        t.id === talk.id ? { ...t, status: "Accepted", decisionReason: null } : t,
      ),
    );
    if (selectedTalk?.id === talk.id) {
      setSelectedTalk({ ...talk, status: "Accepted", decisionReason: null });
    }
    toast({ title: `„${talk.title}" angenommen.` });
  }

  async function reject(talk: Talk, reason: string) {
    if (!id) return;
    const trimmedReason = reason.trim();
    setActionLoading(talk.id);
    const { error } = await apiClient.PUT(
      "/api/Conferences/{conferenceId}/talks/{talkId}/reject",
      {
        params: { path: { conferenceId: id, talkId: talk.id } },
        body: { reason: trimmedReason === "" ? null : trimmedReason },
      },
    );
    setActionLoading(null);
    if (error) {
      toast({
        title: "Ablehnen fehlgeschlagen.",
        description: problemDetail(error),
        variant: "destructive",
      });
      return;
    }
    setTalks((prev) =>
      prev.map((t) =>
        t.id === talk.id
          ? { ...t, status: "Rejected", decisionReason: trimmedReason || null }
          : t,
      ),
    );
    if (selectedTalk?.id === talk.id) {
      setSelectedTalk({
        ...talk,
        status: "Rejected",
        decisionReason: trimmedReason || null,
      });
    }
    toast({ title: `„${talk.title}" abgelehnt.` });
  }

  const FILTER_TABS: { value: StatusFilter; label: string }[] = [
    { value: "All", label: "Alle" },
    { value: "Submitted", label: "Ausstehend" },
    { value: "Accepted", label: "Angenommen" },
    { value: "Rejected", label: "Abgelehnt" },
  ];

  return (
    <PageLayout>
      <Breadcrumbs
        items={[
          { label: "Konferenzen", to: "/organizer/conferences" },
          { label: conferenceName, to: `/organizer/conferences/${id}` },
          { label: "Einreichungen" },
        ]}
      />
      <h1 className="mb-4 text-2xl font-semibold">Einreichungen</h1>

      {programPublished && (
        <p className="text-muted-foreground mb-4 text-sm">
          Das Programm ist veröffentlicht. Einreichungen lassen sich nicht mehr annehmen oder
          ablehnen.
        </p>
      )}

      {/* Filter tabs */}
      <div
        className="mb-4 flex gap-1 border-b"
        role="tablist"
        aria-label="Statusfilter"
      >
        {FILTER_TABS.map((tab) => (
          <button
            key={tab.value}
            role="tab"
            aria-selected={filter === tab.value}
            onClick={() => {
              setFilter(tab.value);
              setPage(1);
            }}
            className={`px-3 py-2 text-sm font-medium transition-colors ${
              filter === tab.value
                ? "border-b-2 border-primary text-foreground"
                : "text-muted-foreground hover:text-foreground"
            }`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {loading ? (
        <div className="space-y-2">
          {Array.from({ length: 5 }).map((_, i) => (
            <Skeleton key={i} className="h-14 w-full" />
          ))}
        </div>
      ) : filtered.length === 0 ? (
        <div className="py-16 text-center">
          <p className="text-muted-foreground text-sm">
            Keine Einreichungen in dieser Kategorie.
          </p>
        </div>
      ) : (
        <div className="border-border overflow-hidden rounded-lg border">
          <table className="w-full text-sm">
            <thead className="bg-muted/50">
              <tr>
                <th className="px-4 py-3 text-left font-medium">Titel</th>
                <th className="px-4 py-3 text-left font-medium">Speaker</th>
                <th className="px-4 py-3 text-left font-medium">Status</th>
                <th className="px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y">
              {filtered.map((talk) => (
                <tr
                  key={talk.id}
                  className="hover:bg-muted/30 cursor-pointer"
                  onClick={() => setSelectedTalk(talk)}
                >
                  <td className="max-w-xs truncate px-4 py-3 font-medium">
                    <button
                      type="button"
                      onClick={(e) => {
                        e.stopPropagation();
                        setSelectedTalk(talk);
                      }}
                      className="hover:text-primary max-w-full truncate text-left underline-offset-2 hover:underline"
                    >
                      {talk.title}
                    </button>
                  </td>
                  <td className="text-muted-foreground px-4 py-3">
                    {speakerNames(talk)}
                  </td>
                  <td className="px-4 py-3">
                    <StatusBadge status={talk.status} />
                  </td>
                  <td
                    className="px-4 py-3 text-right"
                    onClick={(e) => e.stopPropagation()}
                  >
                    <div className="flex justify-end gap-1">
                      {talk.status !== "Accepted" && (
                        <button
                          onClick={() => askToAccept(talk)}
                          disabled={programPublished || actionLoading === talk.id}
                          aria-label={`${talk.title} annehmen`}
                          className="inline-flex h-7 items-center rounded-md bg-primary/10 px-2 text-xs font-medium text-primary hover:bg-primary/20 disabled:opacity-50"
                        >
                          Annehmen
                        </button>
                      )}
                      {talk.status !== "Rejected" && (
                        <button
                          onClick={() => askToReject(talk)}
                          disabled={programPublished || actionLoading === talk.id}
                          aria-label={`${talk.title} ablehnen`}
                          className="text-destructive inline-flex h-7 items-center rounded-md bg-destructive/10 px-2 text-xs font-medium hover:bg-destructive/20 disabled:opacity-50"
                        >
                          Ablehnen
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {!loading && totalPages > 1 && (
        <div className="mt-6 flex items-center justify-center gap-2">
          <button
            onClick={() => setPage((p) => Math.max(1, p - 1))}
            disabled={page === 1}
            className="border-input hover:bg-accent inline-flex h-9 items-center rounded-md border px-3 text-sm disabled:pointer-events-none disabled:opacity-50"
          >
            Zurück
          </button>
          <span className="text-muted-foreground text-sm">
            Seite {page} von {totalPages}
          </span>
          <button
            onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
            disabled={page === totalPages}
            className="border-input hover:bg-accent inline-flex h-9 items-center rounded-md border px-3 text-sm disabled:pointer-events-none disabled:opacity-50"
          >
            Weiter
          </button>
        </div>
      )}

      {/* Detail Sheet */}
      <Sheet
        open={selectedTalk !== null}
        onClose={() => setSelectedTalk(null)}
        title={selectedTalk?.title ?? ""}
      >
        {selectedTalk && (
          <div className="space-y-4">
            {selectedTalk.talkTypeName && (
              <div>
                <p className="text-muted-foreground text-xs font-medium uppercase tracking-wide">
                  Talk-Typ
                </p>
                <p className="mt-1 text-sm">{selectedTalk.talkTypeName}</p>
              </div>
            )}

            <div>
              <p className="text-muted-foreground text-xs font-medium uppercase tracking-wide">
                Speaker
              </p>
              <p className="mt-1 text-sm font-medium">{selectedTalk.speakerName}</p>
              {selectedTalk.speakerBiography && (
                <p className="text-muted-foreground mt-1 text-sm leading-relaxed whitespace-pre-wrap">
                  {selectedTalk.speakerBiography}
                </p>
              )}
            </div>

            {selectedTalk.coSpeakers.length > 0 && (
              <div>
                <p className="text-muted-foreground text-xs font-medium uppercase tracking-wide">
                  Co-Speaker
                </p>
                <ul className="mt-1 space-y-2">
                  {selectedTalk.coSpeakers.map((c) => (
                    <li key={c.speakerId} className="text-sm">
                      <p className="font-medium">{c.speakerName}</p>
                      {c.biography && (
                        <p className="text-muted-foreground mt-0.5 leading-relaxed whitespace-pre-wrap">
                          {c.biography}
                        </p>
                      )}
                    </li>
                  ))}
                </ul>
              </div>
            )}

            <div>
              <p className="text-muted-foreground text-xs font-medium uppercase tracking-wide">
                Status
              </p>
              <div className="mt-1">
                <StatusBadge status={selectedTalk.status} />
              </div>
            </div>

            {selectedTalk.status === "Rejected" && selectedTalk.decisionReason && (
              <div>
                <p className="text-muted-foreground text-xs font-medium uppercase tracking-wide">
                  Begründung der Ablehnung
                </p>
                <p className="mt-1 text-sm leading-relaxed whitespace-pre-wrap">
                  {selectedTalk.decisionReason}
                </p>
              </div>
            )}

            {selectedTalk.tags.length > 0 && (
              <div>
                <p className="text-muted-foreground text-xs font-medium uppercase tracking-wide">
                  Tags
                </p>
                <div className="mt-1 flex flex-wrap gap-1">
                  {selectedTalk.tags.map((tag) => (
                    <span
                      key={tag}
                      className="bg-secondary text-secondary-foreground rounded-full px-2.5 py-0.5 text-xs"
                    >
                      {tag}
                    </span>
                  ))}
                </div>
              </div>
            )}

            <div>
              <p className="text-muted-foreground text-xs font-medium uppercase tracking-wide">
                Abstract
              </p>
              <p className="mt-1 text-sm leading-relaxed whitespace-pre-wrap">
                {selectedTalk.abstract}
              </p>
            </div>

            <div className="flex gap-2 pt-2">
              {selectedTalk.status !== "Accepted" && (
                <button
                  onClick={() => askToAccept(selectedTalk)}
                  disabled={programPublished || actionLoading === selectedTalk.id}
                  className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-9 items-center rounded-md px-3 text-sm font-medium disabled:opacity-50"
                >
                  Annehmen
                </button>
              )}
              {selectedTalk.status !== "Rejected" && (
                <button
                  onClick={() => askToReject(selectedTalk)}
                  disabled={programPublished || actionLoading === selectedTalk.id}
                  className="bg-destructive text-destructive-foreground hover:bg-destructive/90 inline-flex h-9 items-center rounded-md px-3 text-sm font-medium disabled:opacity-50"
                >
                  Ablehnen
                </button>
              )}
            </div>
          </div>
        )}
      </Sheet>

      <ConfirmDialog
        open={rejectTarget !== null}
        onClose={() => setRejectTarget(null)}
        title={`„${rejectTarget?.title}" ablehnen?`}
        onConfirm={() => rejectTarget && reject(rejectTarget, rejectReason)}
        confirmLabel="Ablehnen"
        variant="destructive"
      >
        <label htmlFor="rejection-reason" className="mb-1 block text-sm font-medium">
          Begründung (optional)
        </label>
        <textarea
          id="rejection-reason"
          value={rejectReason}
          onChange={(e) => setRejectReason(e.target.value)}
          maxLength={DECISION_REASON_MAX_LENGTH}
          rows={4}
          className="border-input bg-background mb-1 w-full rounded-md border px-3 py-2 text-sm"
        />
        <p
          className={`mb-4 text-right text-xs ${
            decisionReasonError(rejectReason) ? "text-destructive" : "text-muted-foreground"
          }`}
        >
          {rejectReason.length} / {DECISION_REASON_MAX_LENGTH}
        </p>
      </ConfirmDialog>

      <ConfirmDialog
        open={reacceptTarget !== null}
        onClose={() => setReacceptTarget(null)}
        title={`„${reacceptTarget?.title}" doch annehmen?`}
        description="Die Ablehnung wird zurückgenommen."
        onConfirm={() => reacceptTarget && accept(reacceptTarget)}
        confirmLabel="Annehmen"
      />
    </PageLayout>
  );
}
