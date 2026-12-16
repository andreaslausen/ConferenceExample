import { useState, useEffect, useRef, type FormEvent } from "react";
import { useNavigate, useParams } from "react-router-dom";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout, Breadcrumbs } from "../shared/components/Layout";
import { useToast } from "../shared/components/useToast";
import { SpeakerInfo, WebsiteLink } from "../shared/components/ConferenceCallInfo";
import { submissionReasonText } from "../shared/lib/submissionReason";

type Conference = components["schemas"]["GetAllConferencesDto"];
type ConferenceDetail = components["schemas"]["GetConferenceByIdDto"];
type TalkType = components["schemas"]["GetConferenceTalkTypesDto"];
type Submission = components["schemas"]["GetTalkSubmissionsDto"];

// The conference answers asynchronously. Wait a few seconds for it, so a refusal is reported here
// instead of after a "submitted" message.
const OUTCOME_POLL_MS = 500;
const OUTCOME_ATTEMPTS = 10;

const sleep = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

/**
 * Submits an existing talk to a conference that is currently accepting submissions. The talk type
 * belongs to the conference, so it can only be picked once a conference is chosen.
 */
export default function SubmitTalkPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { toast } = useToast();

  const [conferences, setConferences] = useState<Conference[]>([]);
  const [talkTypes, setTalkTypes] = useState<TalkType[]>([]);
  const [conferenceDetail, setConferenceDetail] = useState<ConferenceDetail | null>(null);
  const [loadingConferences, setLoadingConferences] = useState(true);
  const [loadingTalkTypes, setLoadingTalkTypes] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  const [conferenceId, setConferenceId] = useState("");
  const [talkTypeId, setTalkTypeId] = useState("");

  const mounted = useRef(true);
  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
    };
  }, []);

  useEffect(() => {
    apiClient
      .GET("/api/Conferences", {
        params: { query: { page: 1, pageSize: 100, acceptingSubmissions: true } },
      })
      .then(({ data }) => {
        setConferences(data?.items ?? []);
        setLoadingConferences(false);
      });
  }, []);

  function handleConferenceChange(value: string) {
    setConferenceId(value);
    setTalkTypeId("");
    setTalkTypes([]);
    setConferenceDetail(null);
    setLoadingTalkTypes(value !== "");
  }

  useEffect(() => {
    if (!conferenceId) return;
    let cancelled = false;
    apiClient
      .GET("/api/Conferences/{id}/talk-types", {
        params: { path: { id: conferenceId } },
      })
      .then(({ data }) => {
        if (cancelled) return;
        setTalkTypes(data ?? []);
        setLoadingTalkTypes(false);
      });
    apiClient
      .GET("/api/Conferences/{id}", { params: { path: { id: conferenceId } } })
      .then(({ data }) => {
        if (!cancelled) setConferenceDetail(data ?? null);
      });
    return () => {
      cancelled = true;
    };
  }, [conferenceId]);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (!id || !conferenceId || !talkTypeId) {
      toast({ title: "Bitte Konferenz und Talk-Typ auswählen.", variant: "destructive" });
      return;
    }
    setSubmitting(true);

    const { error, response } = await apiClient.POST("/api/Talks/{id}/submissions", {
      params: { path: { id } },
      body: { conferenceId, talkTypeId },
    });

    if (error) {
      toast({
        title:
          response.status === 409
            ? "Einreichung nicht möglich: Die Konferenz nimmt keine Einreichungen mehr an (Call for Speakers geschlossen oder Einreichungsfrist abgelaufen), oder der Talk ist dort schon eingereicht."
            : "Einreichung fehlgeschlagen.",
        variant: "destructive",
      });
      setSubmitting(false);
      return;
    }

    const outcome = await waitForOutcome(id, conferenceId);
    if (!mounted.current) return;

    if (outcome?.status === "Failed") {
      toast({
        title: "Einreichung nicht möglich.",
        description: submissionReasonText(outcome.reasonCode),
        variant: "destructive",
      });
    } else if (outcome) {
      toast({ title: "Talk eingereicht — die Konferenz prüft die Einreichung." });
    } else {
      toast({ title: "Die Konferenz hat die Einreichung noch nicht bestätigt." });
    }
    navigate(`/my-talks/${id}`);
  }

  async function waitForOutcome(talkId: string, forConferenceId: string) {
    for (let attempt = 0; attempt < OUTCOME_ATTEMPTS; attempt++) {
      const { data } = await apiClient.GET("/api/Talks/{id}/submissions", {
        params: { path: { id: talkId } },
      });
      const submission: Submission | undefined = data?.find(
        (candidate) => candidate.conferenceId === forConferenceId,
      );
      if (submission && submission.status !== "Pending") return submission;
      await sleep(OUTCOME_POLL_MS);
      if (!mounted.current) return null;
    }
    return null;
  }

  return (
    <PageLayout>
      <Breadcrumbs
        items={[
          { label: "Meine Talks", to: "/my-talks" },
          { label: "Einreichen" },
        ]}
      />
      <h1 className="mb-6 text-2xl font-semibold">Talk einreichen</h1>

      {loadingConferences ? (
        <div className="max-w-lg space-y-4">
          <Skeleton className="h-10 w-full" />
          <Skeleton className="h-10 w-full" />
        </div>
      ) : conferences.length === 0 ? (
        <p className="text-muted-foreground text-sm">
          Zurzeit nimmt keine Konferenz Einreichungen an.
        </p>
      ) : (
        <form onSubmit={handleSubmit} className="max-w-lg space-y-4">
          <div>
            <label htmlFor="conference" className="mb-1.5 block text-sm font-medium">
              Konferenz
            </label>
            <select
              id="conference"
              value={conferenceId}
              onChange={(e) => handleConferenceChange(e.target.value)}
              required
              className="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none"
            >
              <option value="">Bitte wählen…</option>
              {conferences.map((conference) => (
                <option key={conference.id} value={conference.id}>
                  {conference.name}
                </option>
              ))}
            </select>
          </div>

          {conferenceDetail &&
            (conferenceDetail.description ||
              conferenceDetail.website ||
              conferenceDetail.speakerNotes ||
              conferenceDetail.submissionDeadline) && (
            <div className="border-border space-y-3 rounded-md border p-4">
              {conferenceDetail.description && (
                <p className="text-sm whitespace-pre-wrap">{conferenceDetail.description}</p>
              )}
              {conferenceDetail.website && <WebsiteLink website={conferenceDetail.website} />}
              <SpeakerInfo
                submissionDeadline={conferenceDetail.submissionDeadline}
                speakerNotes={conferenceDetail.speakerNotes}
              />
            </div>
          )}

          <div>
            <label htmlFor="talkType" className="mb-1.5 block text-sm font-medium">
              Talk-Typ
            </label>
            <select
              id="talkType"
              value={talkTypeId}
              onChange={(e) => setTalkTypeId(e.target.value)}
              required
              disabled={!conferenceId || loadingTalkTypes}
              className="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none disabled:opacity-50"
            >
              <option value="">
                {conferenceId ? "Bitte wählen…" : "Zuerst Konferenz wählen"}
              </option>
              {talkTypes.map((talkType) => (
                <option key={talkType.id} value={talkType.id}>
                  {talkType.name} ({talkType.durationInMinutes} Min.)
                </option>
              ))}
            </select>
          </div>

          <button
            type="submit"
            disabled={submitting}
            className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-9 items-center rounded-md px-4 text-sm font-medium disabled:opacity-50"
          >
            {submitting ? "Wird eingereicht…" : "Einreichen"}
          </button>
        </form>
      )}
    </PageLayout>
  );
}
