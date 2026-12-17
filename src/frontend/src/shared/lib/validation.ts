// The simple input rules the backend enforces, checked up front so a form can say what is wrong
// before it is sent. The backend stays the authority; keep the limits in step with it
// (RegistrationRules, TalkType, Room, SpeakerCompany, SpeakerLink(s), OrganizerNotes and the
// Conference aggregate).

export const PASSWORD_MIN_LENGTH = 8;
export const TALK_TYPE_MIN_MINUTES = 1;
export const TALK_TYPE_MAX_MINUTES = 720;
export const ROOM_MIN_CAPACITY = 1;
export const ROOM_MAX_CAPACITY = 10000;
export const DECISION_REASON_MAX_LENGTH = 1000;
export const REVIEW_COMMENT_MAX_LENGTH = 2000;
export const ORGANIZER_NOTES_MAX_LENGTH = 2000;
export const COMPANY_MAX_LENGTH = 100;
export const LINK_MAX_LENGTH = 200;
export const MAX_ADDITIONAL_LINKS = 3;
export const REVIEW_MIN_RATING = 1;
export const REVIEW_MAX_RATING = 5;

const EMAIL_PATTERN = /^[^\s@<>]+@[^\s@<>.]+(\.[^\s@<>.]+)+$/;

export function emailError(email: string): string | null {
  return EMAIL_PATTERN.test(email) ? null : "Bitte gib eine gültige E-Mail-Adresse ein.";
}

export function passwordError(password: string): string | null {
  const strongEnough =
    password.length >= PASSWORD_MIN_LENGTH && /\p{L}/u.test(password) && /\d/.test(password);
  return strongEnough
    ? null
    : `Das Passwort braucht mindestens ${PASSWORD_MIN_LENGTH} Zeichen, darunter einen Buchstaben und eine Ziffer.`;
}

export function invitationCodeError(code: string): string | null {
  return code.trim() === "" ? "Bitte gib den Einladungscode ein." : null;
}

export function talkTypeDurationError(minutes: number): string | null {
  return Number.isInteger(minutes) &&
    minutes >= TALK_TYPE_MIN_MINUTES &&
    minutes <= TALK_TYPE_MAX_MINUTES
    ? null
    : `Die Dauer muss zwischen ${TALK_TYPE_MIN_MINUTES} und ${TALK_TYPE_MAX_MINUTES} Minuten liegen.`;
}

/** The capacity of a room is optional: an empty field means "not stated". */
export function roomCapacityError(capacity: string): string | null {
  if (capacity.trim() === "") return null;
  const value = Number(capacity);
  return Number.isInteger(value) && value >= ROOM_MIN_CAPACITY && value <= ROOM_MAX_CAPACITY
    ? null
    : `Die Kapazität muss zwischen ${ROOM_MIN_CAPACITY} und ${ROOM_MAX_CAPACITY} Plätzen liegen.`;
}

/** The capacity as the API wants it: a whole number, or nothing for an empty field. */
export function parseRoomCapacity(capacity: string): number | undefined {
  return capacity.trim() === "" ? undefined : Number(capacity);
}

/** The reason for a rejection is optional; it only has a length limit (DecisionReason). */
export function decisionReasonError(reason: string): string | null {
  return reason.trim().length <= DECISION_REASON_MAX_LENGTH
    ? null
    : `Die Begründung darf höchstens ${DECISION_REASON_MAX_LENGTH} Zeichen lang sein.`;
}

/** The internal comment on a submission is optional; it only has a length limit (ReviewComment). */
export function reviewCommentError(comment: string): string | null {
  return comment.trim().length <= REVIEW_COMMENT_MAX_LENGTH
    ? null
    : `Der Kommentar darf höchstens ${REVIEW_COMMENT_MAX_LENGTH} Zeichen lang sein.`;
}

/** The notes for the organizer are optional; they only have a length limit (OrganizerNotes). */
export function organizerNotesError(notes: string): string | null {
  return notes.trim().length <= ORGANIZER_NOTES_MAX_LENGTH
    ? null
    : `Die Hinweise dürfen höchstens ${ORGANIZER_NOTES_MAX_LENGTH} Zeichen lang sein.`;
}

/** The company is optional; it only has a length limit (SpeakerCompany). */
export function companyError(company: string): string | null {
  return company.trim().length <= COMPANY_MAX_LENGTH
    ? null
    : `Die Firma darf höchstens ${COMPANY_MAX_LENGTH} Zeichen lang sein.`;
}

/** A link is optional; if given it is an absolute http(s) URL of limited length (SpeakerLink). */
export function linkError(link: string): string | null {
  const value = link.trim();
  if (value === "") return null;
  if (value.length > LINK_MAX_LENGTH) {
    return `Ein Link darf höchstens ${LINK_MAX_LENGTH} Zeichen lang sein.`;
  }
  try {
    const url = new URL(value);
    if (url.protocol === "http:" || url.protocol === "https:") return null;
  } catch {
    // not a URL at all
  }
  return "Bitte gib einen vollständigen Link mit http:// oder https:// an.";
}

export function titleError(title: string): string | null {
  return title.trim() === "" ? "Bitte gib einen Titel an." : null;
}

/** Today as `YYYY-MM-DD` in UTC, the calendar the backend judges conference dates by. */
export function todayUtc(): string {
  return new Date().toISOString().slice(0, 10);
}

/**
 * The `detail` of a ProblemDetails error body, when the backend sent one, without the
 * "(Parameter '...')" suffix .NET appends to the message of an invalid argument.
 */
export function problemDetail(error: unknown): string | undefined {
  const detail = (error as { detail?: string | null } | undefined)?.detail;
  return detail?.replace(/ \(Parameter '[^']*'\)$/, "") ?? undefined;
}

/** Said when the backend turns a conference name away because the organizer already uses it. */
export const CONFERENCE_NAME_TAKEN = "Du hast bereits eine Konferenz mit diesem Namen.";

/**
 * What to say when saving a conference's name or details failed: the German sentence when the name
 * is taken, else what the backend says (a conflict can also mean that dates would leave planned
 * time slots or talks behind, or that the program is already published).
 */
export function conferenceSaveError(status: number, error: unknown): string | undefined {
  const detail = problemDetail(error);
  return status === 409 && detail?.includes("already have a conference named")
    ? CONFERENCE_NAME_TAKEN
    : detail;
}
