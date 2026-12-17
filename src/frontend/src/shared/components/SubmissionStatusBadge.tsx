const STATUS_LABELS: Record<string, string> = {
  Pending: "Wird geprüft",
  Submitted: "Eingereicht",
  Accepted: "Angenommen",
  Rejected: "Abgelehnt",
  Waitlisted: "Warteliste",
  Failed: "Nicht möglich",
};

const STATUS_COLORS: Record<string, string> = {
  Pending: "bg-muted text-muted-foreground",
  Submitted: "bg-secondary text-secondary-foreground",
  Accepted: "bg-primary/10 text-primary",
  Rejected: "bg-destructive/10 text-destructive",
  Waitlisted: "bg-secondary text-secondary-foreground",
  Failed: "bg-destructive/10 text-destructive",
};

export function SubmissionStatusBadge({ status }: { status: string }) {
  return (
    <span
      className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${STATUS_COLORS[status] ?? "bg-muted text-muted-foreground"}`}
    >
      {STATUS_LABELS[status] ?? status}
    </span>
  );
}
