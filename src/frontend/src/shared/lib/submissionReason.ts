// The Conference BC names why it turned a submission away; the English text it sends along is for
// logs and API clients, not for speakers. Mirrors SubmissionRejectionReason in the backend.
const REASON_TEXTS: Record<string, string> = {
  ConferenceNotFound: "Die Konferenz gibt es nicht (mehr).",
  NotAcceptingSubmissions: "Die Konferenz nimmt keine Einreichungen an.",
  TalkTypeNotOffered: "Die Konferenz bietet den gewählten Talk-Typ nicht an.",
  AlreadySubmitted: "Der Talk ist bei dieser Konferenz bereits eingereicht.",
  SubmissionDeadlinePassed: "Die Einreichungsfrist der Konferenz ist abgelaufen.",
};

const FALLBACK_TEXT = "Die Konferenz hat die Einreichung nicht angenommen.";

export function submissionReasonText(reasonCode: string | null | undefined): string {
  return (reasonCode && REASON_TEXTS[reasonCode]) || FALLBACK_TEXT;
}
