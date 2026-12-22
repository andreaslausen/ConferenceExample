import { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout } from "../shared/components/Layout";
import { NewSubmissionChangeBadge } from "../shared/components/NewSubmissionChangeBadge";
import { SubmissionStatusBadge } from "../shared/components/SubmissionStatusBadge";
import { useToast } from "../shared/components/useToast";
import { apiErrorText } from "../shared/lib/apiError";
import { markTalksSeen, TALK_NOTIFICATIONS_CHANGED } from "../shared/lib/talkNotifications";

type MyTalk = components["schemas"]["GetMyTalksDto"];
type Invitation = components["schemas"]["GetCoSpeakerInvitationsDto"];

const PAGE_SIZE = 10;

/** The talks the speaker was invited to as co-speaker: they join the talk once they accept. */
function InvitationsSection({ onAccepted }: { onAccepted: () => void }) {
  const { toast } = useToast();
  const [invitations, setInvitations] = useState<Invitation[]>([]);
  const [ownerNames, setOwnerNames] = useState<Record<string, string>>({});
  const [busyTalkId, setBusyTalkId] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    apiClient.GET("/api/Talks/invitations").then(({ data }) => {
      if (!cancelled) setInvitations(data ?? []);
    });
    return () => {
      cancelled = true;
    };
  }, []);

  const ownerIdsKey = [...new Set(invitations.map((i) => i.ownerSpeakerId))].join(",");

  useEffect(() => {
    if (ownerIdsKey === "") return;
    let cancelled = false;
    for (const speakerId of ownerIdsKey.split(",")) {
      apiClient
        .GET("/api/Speakers/{id}", { params: { path: { id: speakerId } } })
        .then(({ data }) => {
          if (cancelled || !data) return;
          setOwnerNames((current) => ({
            ...current,
            [speakerId]: `${data.firstName} ${data.lastName}`,
          }));
        });
    }
    return () => {
      cancelled = true;
    };
  }, [ownerIdsKey]);

  async function answer(invitation: Invitation, accept: boolean) {
    setBusyTalkId(invitation.talkId);
    const path = { params: { path: { id: invitation.talkId } } };
    const { error } = accept
      ? await apiClient.POST("/api/Talks/{id}/invitation/accept", path)
      : await apiClient.POST("/api/Talks/{id}/invitation/decline", path);
    setBusyTalkId(null);

    if (error) {
      toast({
        title: "Die Einladung konnte nicht beantwortet werden.",
        description: "Sie wurde möglicherweise zurückgezogen.",
        variant: "destructive",
      });
    } else {
      toast({ title: accept ? "Du bist jetzt Co-Speaker." : "Einladung abgelehnt." });
    }

    setInvitations((current) => current.filter((i) => i.talkId !== invitation.talkId));
    window.dispatchEvent(new Event(TALK_NOTIFICATIONS_CHANGED));
    if (!error && accept) onAccepted();
  }

  if (invitations.length === 0) return null;

  return (
    <section className="mb-8" aria-labelledby="invitations-heading">
      <h2 id="invitations-heading" className="mb-3 text-lg font-semibold">
        Einladungen
      </h2>
      <ul className="space-y-2">
        {invitations.map((invitation) => (
          <li
            key={invitation.talkId}
            className="border-border flex items-center justify-between gap-4 rounded-lg border p-4"
          >
            <div className="min-w-0">
              <p className="truncate text-sm font-medium">{invitation.title}</p>
              <p className="text-muted-foreground mt-0.5 text-xs">
                Einladung von {ownerNames[invitation.ownerSpeakerId] ?? "…"} als Co-Speaker
              </p>
              <p className="text-muted-foreground mt-1 line-clamp-2 text-xs">
                {invitation.abstract}
              </p>
            </div>
            <div className="flex shrink-0 gap-2">
              <button
                type="button"
                onClick={() => answer(invitation, true)}
                disabled={busyTalkId === invitation.talkId}
                aria-label={`Einladung zu „${invitation.title}“ annehmen`}
                className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-8 items-center rounded-md px-3 text-xs font-medium disabled:pointer-events-none disabled:opacity-50"
              >
                Annehmen
              </button>
              <button
                type="button"
                onClick={() => answer(invitation, false)}
                disabled={busyTalkId === invitation.talkId}
                aria-label={`Einladung zu „${invitation.title}“ ablehnen`}
                className="border-input hover:bg-accent inline-flex h-8 items-center rounded-md border px-3 text-xs disabled:pointer-events-none disabled:opacity-50"
              >
                Ablehnen
              </button>
            </div>
          </li>
        ))}
      </ul>
    </section>
  );
}

export default function MyTalksPage() {
  const { toast } = useToast();
  const [talks, setTalks] = useState<MyTalk[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [reloadToken, setReloadToken] = useState(0);

  // Reset to the loading state during render when the query changes (not inside the effect).
  const requestKey = `${page}:${reloadToken}`;
  const [loadedKey, setLoadedKey] = useState(requestKey);
  if (loadedKey !== requestKey) {
    setLoadedKey(requestKey);
    setLoading(true);
  }

  useEffect(() => {
    let cancelled = false;

    apiClient
      .GET("/api/Talks/my-talks", { params: { query: { page, pageSize: PAGE_SIZE } } })
      .then(({ data }) => {
        if (cancelled) return;
        setTalks(data?.items ?? []);
        setTotalCount(Number(data?.totalCount ?? 0));
        setLoading(false);
        // The list shows what is new as of this response; from now on it is no longer news.
        // Only talks with news are reported: every look is recorded as an event.
        void markTalksSeen(
          (data?.items ?? [])
            .filter((talk) =>
              talk.submissions.some((item) => item.hasNewDecision || item.hasNewSchedule),
            )
            .map((talk) => talk.id),
        );
      });

    return () => {
      cancelled = true;
    };
  }, [page, reloadToken]);

  async function handleDelete(talk: MyTalk) {
    if (
      !window.confirm(
        `Talk „${talk.title}“ löschen? Bereits eingereichte Fassungen bleiben bei den Konferenzen erhalten.`,
      )
    ) {
      return;
    }

    const { error } = await apiClient.DELETE("/api/Talks/{id}", {
      params: { path: { id: talk.id } },
    });

    if (error) {
      toast({
        title: "Talk konnte nicht gelöscht werden.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }

    toast({ title: "Talk gelöscht." });
    setReloadToken((t) => t + 1);
  }

  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

  return (
    <PageLayout>
      <div className="mb-6 flex items-center justify-between">
        <h1 className="text-2xl font-semibold">Meine Talks</h1>
        <Link
          to="/my-talks/new"
          className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-9 items-center rounded-md px-3 text-sm font-medium"
        >
          Neuer Talk
        </Link>
      </div>

      <InvitationsSection onAccepted={() => setReloadToken((t) => t + 1)} />

      {loading ? (
        <div className="space-y-3">
          {Array.from({ length: 5 }).map((_, i) => (
            <Skeleton key={i} className="h-16 w-full rounded-lg" />
          ))}
        </div>
      ) : talks.length === 0 ? (
        <div className="py-20 text-center">
          <p className="text-muted-foreground text-base">Du hast noch keine Talks angelegt.</p>
          <Link to="/my-talks/new" className="text-primary mt-2 inline-block text-sm underline">
            Jetzt anlegen
          </Link>
        </div>
      ) : (
        <div className="space-y-2">
          {talks.map((talk) => (
            <div
              key={talk.id}
              className="border-border flex items-center justify-between rounded-lg border p-4"
            >
              <div className="min-w-0 flex-1">
                <div className="flex items-center gap-2">
                  <Link
                    to={`/my-talks/${talk.id}`}
                    className="hover:text-primary truncate text-sm font-medium"
                  >
                    {talk.title}
                  </Link>
                  {!talk.isOwner && (
                    <span className="bg-secondary text-secondary-foreground shrink-0 rounded-full px-2 py-0.5 text-xs font-medium">
                      Co-Speaker
                    </span>
                  )}
                </div>
                <p className="text-muted-foreground mt-0.5 truncate text-xs">
                  {Number(talk.submissionCount) === 0
                    ? "Noch nicht eingereicht"
                    : `${talk.submissionCount} Einreichung${Number(talk.submissionCount) === 1 ? "" : "en"}`}
                  {talk.coSpeakerIds.length > 0 &&
                    ` · ${talk.coSpeakerIds.length} Co-Speaker`}
                  {talk.tags.length > 0 && ` · ${talk.tags.join(", ")}`}
                </p>
                {talk.submissions.length > 0 && (
                  <ul className="mt-2 flex flex-wrap gap-x-4 gap-y-1">
                    {talk.submissions.map((submission) => (
                      <li
                        key={submission.conferenceId}
                        className="flex items-center gap-1.5 text-xs"
                      >
                        <span className="text-muted-foreground">
                          {submission.conferenceName || submission.conferenceId}
                        </span>
                        <SubmissionStatusBadge status={submission.status} />
                        <NewSubmissionChangeBadge
                          hasNewDecision={submission.hasNewDecision}
                          hasNewSchedule={submission.hasNewSchedule}
                        />
                      </li>
                    ))}
                  </ul>
                )}
              </div>
              {talk.isOwner && (
                <div className="ml-4 flex items-center gap-2">
                  <Link
                    to={`/my-talks/${talk.id}/submit`}
                    className="border-input hover:bg-accent inline-flex h-8 items-center rounded-md border px-2.5 text-xs"
                  >
                    Einreichen
                  </Link>
                  <Link
                    to={`/my-talks/${talk.id}/edit`}
                    className="border-input hover:bg-accent inline-flex h-8 items-center rounded-md border px-2.5 text-xs"
                  >
                    Bearbeiten
                  </Link>
                  <button
                    onClick={() => handleDelete(talk)}
                    className="border-input text-destructive hover:bg-destructive/10 inline-flex h-8 items-center rounded-md border px-2.5 text-xs"
                  >
                    Löschen
                  </button>
                </div>
              )}
            </div>
          ))}
        </div>
      )}

      {!loading && totalPages > 1 && (
        <div className="mt-8 flex items-center justify-center gap-2">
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
    </PageLayout>
  );
}
