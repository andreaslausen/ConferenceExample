/** Marks a submission whose decision or schedule changed since the speaker last looked at the talk. */
export function NewSubmissionChangeBadge({
  hasNewDecision,
  hasNewSchedule,
}: {
  hasNewDecision: boolean;
  hasNewSchedule: boolean;
}) {
  if (!hasNewDecision && !hasNewSchedule) return null;

  const what = [hasNewDecision && "Entscheidung", hasNewSchedule && "Zeitplan"]
    .filter(Boolean)
    .join(", ");

  return (
    <span className="bg-primary text-primary-foreground inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium">
      Neu: {what}
    </span>
  );
}
