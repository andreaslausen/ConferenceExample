import { formatDateTime, isSubmissionDeadlinePassed } from "../lib/conferenceFormat";

const LABEL = "text-muted-foreground text-xs font-medium uppercase tracking-wide";

interface WebsiteLinkProps {
  website: string;
}

/** The conference's web site as an external link. */
export function WebsiteLink({ website }: WebsiteLinkProps) {
  return (
    <a
      href={website}
      target="_blank"
      rel="noopener noreferrer"
      className="text-primary block w-fit text-sm underline-offset-2 hover:underline"
    >
      {website}
    </a>
  );
}

interface SpeakerInfoProps {
  submissionDeadline: string | null | undefined;
  speakerNotes: string | null | undefined;
}

/**
 * What a speaker needs to know before submitting: until when talks are accepted and what the
 * conference asks for. Renders nothing when the conference has neither.
 */
export function SpeakerInfo({ submissionDeadline, speakerNotes }: SpeakerInfoProps) {
  if (!submissionDeadline && !speakerNotes) return null;

  return (
    <div className="space-y-3">
      {submissionDeadline && (
        <div>
          <p className={LABEL}>Einreichungsfrist</p>
          <p
            className={`mt-1 text-sm ${isSubmissionDeadlinePassed(submissionDeadline) ? "text-destructive" : ""}`}
          >
            {formatDateTime(submissionDeadline)}
            {isSubmissionDeadlinePassed(submissionDeadline) && " (abgelaufen)"}
          </p>
        </div>
      )}
      {speakerNotes && (
        <div>
          <p className={LABEL}>Hinweise für Speaker</p>
          <p className="mt-1 text-sm whitespace-pre-wrap">{speakerNotes}</p>
        </div>
      )}
    </div>
  );
}
