import { useState, useEffect } from "react";
import { useParams, Link } from "react-router-dom";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout, Breadcrumbs } from "../shared/components/Layout";
import { NewSubmissionChangeBadge } from "../shared/components/NewSubmissionChangeBadge";
import { SubmissionStatusBadge } from "../shared/components/SubmissionStatusBadge";
import { useToast } from "../shared/components/useToast";
import { apiErrorText } from "../shared/lib/apiError";
import { submissionReasonText } from "../shared/lib/submissionReason";
import { markTalksSeen } from "../shared/lib/talkNotifications";
import { languageLabel, levelLabel } from "../shared/lib/talkDetails";

type Talk = components["schemas"]["GetTalkByIdDto"];
type Submission = components["schemas"]["GetTalkSubmissionsDto"];
type SpeakerHit = components["schemas"]["SearchSpeakersDto"];

const POLL_INTERVAL_MS = 3000;

// What the conference has decided on a submission the speaker can still ask back: everything but
// an accepted talk, and a submission the conference has not confirmed yet.
const WITHDRAWABLE_STATUSES = ["Submitted", "Rejected", "Waitlisted", "Failed"];

// Withdrawals waiting for the conference's answer, by conference id. The value is the submission's
// last refusal from before the request: a different one is the answer to this request.
type PendingWithdrawals = Record<string, string | null>;

function openWithdrawals(submissions: Submission[]): PendingWithdrawals {
  return Object.fromEntries(
    submissions
      .filter((submission) => submission.withdrawalRequested)
      .map((submission) => [submission.conferenceId, submission.withdrawalRefusedAt ?? null]),
  );
}

function isRefused(submission: Submission, pending: PendingWithdrawals) {
  return (
    submission.conferenceId in pending &&
    (submission.withdrawalRefusedAt ?? null) !== pending[submission.conferenceId]
  );
}

// Mirrors Talk.MaxCoSpeakers in the backend domain; pending invitations count towards it.
const MAX_CO_SPEAKERS = 3;

// Mirrors SearchTerm.MinLength in the speaker domain; shorter terms are rejected by the API.
const MIN_SEARCH_LENGTH = 3;
const SEARCH_DEBOUNCE_MS = 300;

function formatDate(value: string) {
  return new Date(value).toLocaleDateString("de-DE", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  });
}

/** E.g. "Mo., 18.05.2027, 09:00–09:45 Uhr · Saal Elbe"; the room is left out until one is assigned. */
function formatSchedule(submission: Submission): string | null {
  if (!submission.slotStart || !submission.slotEnd) return null;

  const day = new Intl.DateTimeFormat("de-DE", {
    weekday: "short",
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  }).format(new Date(submission.slotStart));
  const time = new Intl.DateTimeFormat("de-DE", { hour: "2-digit", minute: "2-digit" });
  const range = `${time.format(new Date(submission.slotStart))}–${time.format(new Date(submission.slotEnd))} Uhr`;

  return [`${day}, ${range}`, submission.roomName].filter(Boolean).join(" · ");
}

/**
 * The talk's owner, co-speakers and invited speakers. Only the owner manages them; for a
 * co-speaker the section is read-only. The owner finds other speakers by name (speaker search) and
 * invites one; the speaker becomes a co-speaker once they accept. Nobody has to know or type a
 * speaker id.
 */
function CoSpeakersSection({
  talk,
  isOwner,
  onChange,
}: {
  talk: Talk;
  isOwner: boolean;
  onChange: (change: Pick<Talk, "coSpeakerIds" | "invitedSpeakerIds">) => void;
}) {
  const { toast } = useToast();
  const [names, setNames] = useState<Record<string, string>>({});
  const [searchInput, setSearchInput] = useState("");
  const [hits, setHits] = useState<SpeakerHit[]>([]);
  const [totalHits, setTotalHits] = useState(0);
  const [searched, setSearched] = useState(false);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const speakerIds = [talk.speakerId, ...talk.coSpeakerIds, ...talk.invitedSpeakerIds];
  const idsKey = speakerIds.join(",");

  useEffect(() => {
    let cancelled = false;
    for (const speakerId of idsKey.split(",")) {
      apiClient
        .GET("/api/Speakers/{id}", { params: { path: { id: speakerId } } })
        .then(({ data }) => {
          if (cancelled || !data) return;
          setNames((current) => ({
            ...current,
            [speakerId]: `${data.firstName} ${data.lastName}`,
          }));
        });
    }
    return () => {
      cancelled = true;
    };
  }, [idsKey]);

  const searchTerm = searchInput.trim();
  const searchable = searchTerm.length >= MIN_SEARCH_LENGTH;

  useEffect(() => {
    if (!searchable) return;
    let cancelled = false;
    const timeout = setTimeout(() => {
      apiClient
        .GET("/api/Speakers", { params: { query: { query: searchTerm } } })
        .then(({ data, error }) => {
          if (cancelled) return;
          if (error || !data) {
            setHits([]);
            setTotalHits(0);
            setFormError("Die Speaker-Suche ist fehlgeschlagen.");
            setSearched(true);
            return;
          }
          setFormError(null);
          setHits(data.items);
          setTotalHits(Number(data.totalCount));
          setSearched(true);
        });
    }, SEARCH_DEBOUNCE_MS);
    return () => {
      cancelled = true;
      clearTimeout(timeout);
    };
  }, [searchable, searchTerm]);

  const nameOf = (speakerId: string) => names[speakerId] ?? "Speaker wird geladen…";
  const isFull = talk.coSpeakerIds.length + talk.invitedSpeakerIds.length >= MAX_CO_SPEAKERS;
  // Hide the owner and everyone who is already on the talk or invited from the search results.
  const candidates = hits.filter((hit) => !speakerIds.includes(hit.id));

  async function handleInvite(speaker: SpeakerHit) {
    setFormError(null);

    setBusy(true);
    const { error, response } = await apiClient.POST("/api/Talks/{id}/co-speakers", {
      params: { path: { id: talk.id } },
      body: { speakerId: speaker.id },
    });
    setBusy(false);

    if (error) {
      setFormError(
        response.status === 404
          ? "Zu diesem Speaker gibt es kein Speaker-Profil."
          : response.status === 403
            ? "Nur der Owner kann Co-Speaker verwalten."
            : response.status === 409
              ? `Der Speaker kann nicht eingeladen werden (maximal ${MAX_CO_SPEAKERS} Co-Speaker einschließlich offener Einladungen, nicht beim eingereichten oder gelöschten Talk).`
              : "Einladung konnte nicht verschickt werden.",
      );
      return;
    }

    setNames((current) => ({
      ...current,
      [speaker.id]: `${speaker.firstName} ${speaker.lastName}`,
    }));
    setSearchInput("");
    setHits([]);
    setSearched(false);
    toast({ title: "Einladung verschickt." });
    onChange({
      coSpeakerIds: talk.coSpeakerIds,
      invitedSpeakerIds: [...talk.invitedSpeakerIds, speaker.id],
    });
  }

  async function handleRemove(speakerId: string) {
    const invited = talk.invitedSpeakerIds.includes(speakerId);
    const question = invited
      ? `Einladung an ${nameOf(speakerId)} zurückziehen?`
      : `${nameOf(speakerId)} als Co-Speaker entfernen?`;
    if (!window.confirm(question)) return;

    setBusy(true);
    const { error } = await apiClient.DELETE("/api/Talks/{id}/co-speakers/{speakerId}", {
      params: { path: { id: talk.id, speakerId } },
    });
    setBusy(false);

    if (error) {
      toast({
        title: invited
          ? "Einladung konnte nicht zurückgezogen werden."
          : "Co-Speaker konnte nicht entfernt werden.",
        variant: "destructive",
      });
      return;
    }

    toast({ title: invited ? "Einladung zurückgezogen." : "Co-Speaker entfernt." });
    onChange({
      coSpeakerIds: talk.coSpeakerIds.filter((id) => id !== speakerId),
      invitedSpeakerIds: talk.invitedSpeakerIds.filter((id) => id !== speakerId),
    });
  }

  return (
    <section className="mb-10" aria-labelledby="speakers-heading">
      <h2 id="speakers-heading" className="mb-3 text-lg font-semibold">
        Speaker
      </h2>

      <ul className="space-y-2">
        <li className="border-border flex items-center justify-between rounded-lg border p-3">
          <span className="text-sm font-medium">{nameOf(talk.speakerId)}</span>
          <span className="bg-primary/10 text-primary rounded-full px-2.5 py-0.5 text-xs font-medium">
            Owner
          </span>
        </li>
        {talk.coSpeakerIds.map((speakerId) => (
          <li
            key={speakerId}
            className="border-border flex items-center justify-between rounded-lg border p-3"
          >
            <span className="text-sm font-medium">{nameOf(speakerId)}</span>
            <div className="flex items-center gap-2">
              <span className="bg-secondary text-secondary-foreground rounded-full px-2.5 py-0.5 text-xs font-medium">
                Co-Speaker
              </span>
              {isOwner && (
                <button
                  type="button"
                  onClick={() => handleRemove(speakerId)}
                  disabled={busy}
                  aria-label={`${nameOf(speakerId)} als Co-Speaker entfernen`}
                  className="border-input text-destructive hover:bg-destructive/10 inline-flex h-8 items-center rounded-md border px-2.5 text-xs disabled:pointer-events-none disabled:opacity-50"
                >
                  Entfernen
                </button>
              )}
            </div>
          </li>
        ))}
        {talk.invitedSpeakerIds.map((speakerId) => (
          <li
            key={speakerId}
            className="border-border flex items-center justify-between rounded-lg border border-dashed p-3"
          >
            <span className="text-muted-foreground text-sm font-medium">{nameOf(speakerId)}</span>
            <div className="flex items-center gap-2">
              <span className="bg-secondary text-secondary-foreground rounded-full px-2.5 py-0.5 text-xs font-medium">
                Einladung offen
              </span>
              {isOwner && (
                <button
                  type="button"
                  onClick={() => handleRemove(speakerId)}
                  disabled={busy}
                  aria-label={`Einladung an ${nameOf(speakerId)} zurückziehen`}
                  className="border-input hover:bg-accent inline-flex h-8 items-center rounded-md border px-2.5 text-xs disabled:pointer-events-none disabled:opacity-50"
                >
                  Zurückziehen
                </button>
              )}
            </div>
          </li>
        ))}
      </ul>

      {isOwner &&
        (isFull ? (
          <p className="text-muted-foreground mt-3 text-sm">
            Maximal {MAX_CO_SPEAKERS} Co-Speaker erreicht, offene Einladungen eingerechnet. Entferne
            einen oder ziehe eine Einladung zurück, um einen anderen einzuladen.
          </p>
        ) : (
          <div className="mt-4 max-w-lg space-y-1.5">
            <label htmlFor="co-speaker-search" className="text-sm font-medium">
              Co-Speaker einladen
            </label>
            <input
              id="co-speaker-search"
              type="search"
              value={searchInput}
              onChange={(e) => {
                setSearchInput(e.target.value);
                setFormError(null);
                if (e.target.value.trim().length < MIN_SEARCH_LENGTH) {
                  setHits([]);
                  setSearched(false);
                }
              }}
              placeholder={`Speaker nach Namen suchen (mindestens ${MIN_SEARCH_LENGTH} Zeichen)`}
              autoComplete="off"
              aria-invalid={formError !== null}
              aria-describedby={formError ? "co-speaker-error" : undefined}
              className="border-input bg-background focus-visible:ring-ring flex h-10 w-full rounded-md border px-3 py-2 text-sm focus-visible:ring-2 focus-visible:outline-none"
            />
            {formError && (
              <p id="co-speaker-error" role="alert" className="text-destructive text-sm">
                {formError}
              </p>
            )}
            {searchable && searched && (
              <div aria-live="polite">
                {candidates.length === 0 ? (
                  <p className="text-muted-foreground text-sm">
                    Kein passender Speaker gefunden. Der Speaker braucht ein Profil, um gefunden
                    zu werden.
                  </p>
                ) : (
                  <ul className="border-border divide-border divide-y rounded-md border">
                    {candidates.map((hit) => (
                      <li key={hit.id} className="flex items-center justify-between gap-2 p-2.5">
                        <span className="text-sm">
                          {hit.firstName} {hit.lastName}
                        </span>
                        <button
                          type="button"
                          onClick={() => handleInvite(hit)}
                          disabled={busy}
                          aria-label={`${hit.firstName} ${hit.lastName} als Co-Speaker einladen`}
                          className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-8 items-center rounded-md px-3 text-xs font-medium disabled:pointer-events-none disabled:opacity-50"
                        >
                          Einladen
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
                {totalHits > hits.length && (
                  <p className="text-muted-foreground mt-1.5 text-xs">
                    Es gibt weitere Treffer. Grenze die Suche mit mehr Zeichen ein.
                  </p>
                )}
              </div>
            )}
          </div>
        ))}
    </section>
  );
}

/**
 * A speaker's own talk, with every conference it was submitted to and what came of it. The
 * submitted content is a snapshot — it does not change when the talk is edited afterwards.
 */
export default function TalkDetailPage() {
  const { id } = useParams<{ id: string }>();
  const [talk, setTalk] = useState<Talk | null>(null);
  const [mySpeakerId, setMySpeakerId] = useState<string | null>(null);
  const [submissions, setSubmissions] = useState<Submission[]>([]);
  const [pendingWithdrawals, setPendingWithdrawals] = useState<PendingWithdrawals>({});
  const [withdrawing, setWithdrawing] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const { toast } = useToast();

  // Reset to the loading state during render when the talk changes (not inside the effect).
  const [loadedId, setLoadedId] = useState(id);
  if (loadedId !== id) {
    setLoadedId(id);
    setLoading(true);
    setError(null);
    setPendingWithdrawals({});
  }

  useEffect(() => {
    apiClient.GET("/api/Speakers/profile").then(({ data }) => setMySpeakerId(data?.id ?? null));
  }, []);

  useEffect(() => {
    if (!id) return;
    let cancelled = false;
    let pollTimeout: ReturnType<typeof setTimeout> | undefined;

    async function load(showSkeleton: boolean) {
      const [talkResult, submissionsResult] = await Promise.all([
        apiClient.GET("/api/Talks/{id}", { params: { path: { id: id! } } }),
        apiClient.GET("/api/Talks/{id}/submissions", { params: { path: { id: id! } } }),
      ]);
      if (cancelled) return;

      if (talkResult.error || !talkResult.data) {
        setError("Talk konnte nicht geladen werden.");
        setLoading(false);
        return;
      }

      // Only the first load sets the talk: the read model is eventually consistent, so a later
      // poll could otherwise overwrite a co-speaker change that was just made.
      if (showSkeleton) setTalk(talkResult.data);
      const items = submissionsResult.data ?? [];
      setSubmissions(items);
      // Only adds: the answers are taken off by the poll that follows them.
      setPendingWithdrawals((current) => ({ ...openWithdrawals(items), ...current }));
      setLoading(false);

      // What is new is shown as of this response; from now on it is no longer news. A decision
      // that arrives while the page is open is marked the same way.
      if (items.some((item) => item.hasNewDecision || item.hasNewSchedule)) {
        void markTalksSeen([id!]);
      }

      // A fresh submission stays Pending until the conference has processed it — poll quietly
      // so the badge settles on its own instead of the speaker having to reload.
      if (items.some((submission) => submission.status === "Pending")) {
        pollTimeout = setTimeout(() => load(false), POLL_INTERVAL_MS);
      }
    }

    load(true);

    return () => {
      cancelled = true;
      if (pollTimeout) clearTimeout(pollTimeout);
    };
  }, [id]);

  // The conference answers a withdrawal asynchronously: the submission is gone once it is
  // confirmed, and names a new refusal once it is refused. Until one of the two has arrived, the
  // page keeps asking.
  const isBeingWithdrawn = (submission: Submission) =>
    submission.status !== "Accepted" &&
    submission.conferenceId in pendingWithdrawals &&
    !isRefused(submission, pendingWithdrawals);
  const awaitingWithdrawal = Object.keys(pendingWithdrawals).length > 0;

  useEffect(() => {
    if (!awaitingWithdrawal) return;
    let cancelled = false;
    const interval = setInterval(async () => {
      const { data } = await apiClient.GET("/api/Talks/{id}/submissions", {
        params: { path: { id: id! } },
      });
      if (cancelled || !data) return;

      const refused = data.filter((submission) => isRefused(submission, pendingWithdrawals));
      for (const submission of refused) {
        const name = submission.conferenceName || submission.conferenceId;
        toast({
          title: "Rücknahme abgelehnt.",
          description: `Der Talk war bei „${name}“ bereits angenommen.`,
          variant: "destructive",
        });
      }

      setSubmissions(data);
      setPendingWithdrawals((current) => {
        const listed = { ...openWithdrawals(data), ...current };
        return Object.fromEntries(
          data
            .filter((item) => item.conferenceId in listed && !refused.includes(item))
            .map((item) => [item.conferenceId, listed[item.conferenceId]]),
        );
      });
      if (data.some((item) => item.hasNewDecision || item.hasNewSchedule)) {
        void markTalksSeen([id!]);
      }
    }, POLL_INTERVAL_MS);

    return () => {
      cancelled = true;
      clearInterval(interval);
    };
  }, [id, awaitingWithdrawal, pendingWithdrawals, toast]);

  if (loading) {
    return (
      <PageLayout>
        <div className="space-y-6">
          <Skeleton className="h-8 w-3/4" />
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-4 w-2/3" />
        </div>
      </PageLayout>
    );
  }

  if (error || !talk) {
    return (
      <PageLayout>
        <p role="alert" className="text-destructive text-sm">
          {error ?? "Talk nicht gefunden."}
        </p>
      </PageLayout>
    );
  }

  const isOwner = mySpeakerId === talk.speakerId;
  async function handleWithdraw(submission: Submission) {
    const name = submission.conferenceName || submission.conferenceId;
    if (!window.confirm(`Einreichung bei „${name}“ zurückziehen?`)) return;

    setWithdrawing(true);
    const { error: withdrawError } = await apiClient.DELETE(
      "/api/Talks/{id}/submissions/{conferenceId}",
      { params: { path: { id: talk!.id, conferenceId: submission.conferenceId } } },
    );
    setWithdrawing(false);

    if (withdrawError) {
      toast({
        title: "Einreichung konnte nicht zurückgezogen werden.",
        description: apiErrorText(withdrawError),
        variant: "destructive",
      });
      return;
    }

    setPendingWithdrawals((current) => ({
      ...current,
      [submission.conferenceId]: submission.withdrawalRefusedAt ?? null,
    }));
    toast({ title: "Rücknahme angefragt." });
  }

  return (
    <PageLayout>
      <Breadcrumbs items={[{ label: "Meine Talks", to: "/my-talks" }, { label: talk.title }]} />

      <div className="mb-6 flex items-start justify-between gap-4">
        <h1 className="text-2xl font-semibold">{talk.title}</h1>
        {isOwner && (
          <div className="flex shrink-0 gap-2">
            <Link
              to={`/my-talks/${talk.id}/submit`}
              className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-9 items-center rounded-md px-3 text-sm font-medium"
            >
              Einreichen
            </Link>
            <Link
              to={`/my-talks/${talk.id}/edit`}
              className="border-input hover:bg-accent inline-flex h-9 items-center rounded-md border px-3 text-sm"
            >
              Bearbeiten
            </Link>
          </div>
        )}
      </div>

      {talk.tags.length > 0 && (
        <div className="mb-6 flex flex-wrap gap-2">
          {talk.tags.map((tag) => (
            <span
              key={tag}
              className="bg-secondary text-secondary-foreground rounded-full px-2.5 py-0.5 text-xs font-medium"
            >
              {tag}
            </span>
          ))}
        </div>
      )}

      <p className="text-foreground mb-6 leading-relaxed whitespace-pre-wrap">{talk.abstract}</p>

      {(talk.language || talk.level || talk.organizerNotes) && (
        <dl className="mb-10 space-y-2 text-sm">
          {talk.language && (
            <div className="flex gap-2">
              <dt className="text-muted-foreground w-40 shrink-0">Sprache</dt>
              <dd>{languageLabel(talk.language)}</dd>
            </div>
          )}
          {talk.level && (
            <div className="flex gap-2">
              <dt className="text-muted-foreground w-40 shrink-0">Level</dt>
              <dd>{levelLabel(talk.level)}</dd>
            </div>
          )}
          {talk.organizerNotes && (
            <div className="flex gap-2">
              <dt className="text-muted-foreground w-40 shrink-0">Hinweise an den Organizer</dt>
              <dd className="whitespace-pre-wrap">{talk.organizerNotes}</dd>
            </div>
          )}
        </dl>
      )}
      {!talk.language && !talk.level && !talk.organizerNotes && <div className="mb-4" />}

      {mySpeakerId !== null && !isOwner && (
        <p className="text-muted-foreground mb-6 text-sm">
          Du bist Co-Speaker dieses Talks. Ändern, Einreichen und Löschen kann nur der Owner.
        </p>
      )}

      <CoSpeakersSection
        talk={talk}
        isOwner={isOwner}
        onChange={(change) => setTalk({ ...talk, ...change })}
      />

      <h2 className="mb-3 text-lg font-semibold">Einreichungen</h2>

      {submissions.length === 0 ? (
        <p className="text-muted-foreground text-sm">
          Dieser Talk ist noch nirgends eingereicht.
        </p>
      ) : (
        <div className="space-y-2">
          {submissions.map((submission) => (
            <div
              key={submission.conferenceId}
              className="border-border rounded-lg border p-4"
            >
              <div className="flex items-center justify-between gap-4">
                <div className="min-w-0">
                  <p className="truncate text-sm font-medium">
                    {submission.conferenceName || submission.conferenceId}
                  </p>
                  <p className="text-muted-foreground mt-0.5 text-xs">
                    Eingereicht am {formatDate(submission.submittedAt)} als „{submission.title}“
                  </p>
                </div>
                <div className="flex shrink-0 items-center gap-2">
                  <SubmissionStatusBadge status={submission.status} />
                  <NewSubmissionChangeBadge
                    hasNewDecision={submission.hasNewDecision}
                    hasNewSchedule={submission.hasNewSchedule}
                  />
                  {isBeingWithdrawn(submission) ? (
                    <span className="text-muted-foreground text-xs">Wird zurückgezogen …</span>
                  ) : (
                    isOwner &&
                    WITHDRAWABLE_STATUSES.includes(submission.status) && (
                      <button
                        type="button"
                        onClick={() => handleWithdraw(submission)}
                        disabled={withdrawing}
                        aria-label={`Einreichung bei ${submission.conferenceName || submission.conferenceId} zurückziehen`}
                        className="border-input hover:bg-accent inline-flex h-8 items-center rounded-md border px-2.5 text-xs disabled:pointer-events-none disabled:opacity-50"
                      >
                        Zurückziehen
                      </button>
                    )
                  )}
                </div>
              </div>
              {submission.status === "Accepted" && formatSchedule(submission) && (
                <p className="mt-2 text-sm font-medium">{formatSchedule(submission)}</p>
              )}
              {submission.status === "Rejected" && submission.decisionReason && (
                <div className="mt-2">
                  <p className="text-muted-foreground text-xs font-medium">
                    Begründung des Organizers
                  </p>
                  <p className="mt-0.5 text-sm whitespace-pre-wrap">
                    {submission.decisionReason}
                  </p>
                </div>
              )}
              {submission.status === "Failed" && (
                <p className="text-muted-foreground mt-2 text-xs">
                  {submissionReasonText(submission.reasonCode)}
                </p>
              )}
            </div>
          ))}
        </div>
      )}
    </PageLayout>
  );
}
