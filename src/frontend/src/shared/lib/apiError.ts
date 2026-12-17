// The one place that turns an error response of the API into a German text for the UI. The
// backend's messages (the `detail` of a ProblemDetails, the `message` of the registration's error
// response) are English and meant for API clients and logs, so they are never shown. Every page
// that reports a failed request goes through `apiErrorText`.
//
// Three ways to a text, in this order:
//   1. The stable `errorCode` the backend sends for failures the UI has to tell apart
//      (ERROR_CODE_TEXTS). Prefer this for a new case: it survives a reworded message.
//   2. The English `detail`, recognised by a pattern (DETAIL_PATTERNS) — the business rules of the
//      domain, whose messages name a room, a status or a number the German text repeats.
//   3. The HTTP status (STATUS_TEXTS), so that nothing unknown ever reaches the user in English.
//
// When a backend message that the UI can show is added or reworded, update the table here; a
// message that matches no pattern falls back to the general text of its status.

type ErrorText = string | ((match: RegExpMatchArray) => string);

/** Texts for the `errorCode`s of the backend (ConferenceExample.*.Application ErrorCodes and AuthenticationErrorCodes). */
const ERROR_CODE_TEXTS: Record<string, string> = {
  "conference-name-taken": "Du hast bereits eine Konferenz mit diesem Namen.",
  "speaker-profile-required": "Lege zuerst dein Speaker-Profil an.",
  "talk-in-published-program":
    "Der Talk gehört zum veröffentlichten Programm einer Konferenz und kann nicht mehr geändert, gelöscht oder zurückgezogen werden.",
  "conference-not-accepting-submissions":
    "Die Konferenz nimmt keine Einreichungen mehr an (Call for Speakers geschlossen oder Einreichungsfrist abgelaufen).",
  "submission-accepted":
    "Die Konferenz hat den Talk angenommen; die Einreichung kann nicht mehr zurückgezogen werden.",
  "submission-not-confirmed":
    "Die Konferenz hat den Eingang der Einreichung noch nicht bestätigt. Versuche es gleich noch einmal.",
  "co-speaker-profile-not-found": "Zu diesem Speaker gibt es kein Speaker-Profil.",
  "organizer-registration-disabled":
    "Die Registrierung als Organizer ist auf diesem Server nicht freigeschaltet.",
  "invitation-code-required": "Bitte gib den Einladungscode ein.",
  "invitation-code-invalid": "Der Einladungscode ist nicht gültig.",
  "email-required": "Bitte gib eine E-Mail-Adresse ein.",
  "email-invalid": "Bitte gib eine gültige E-Mail-Adresse ein.",
  "password-too-weak":
    "Das Passwort braucht mindestens 8 Zeichen, darunter einen Buchstaben und eine Ziffer.",
  "password-too-long": "Das Passwort darf höchstens 128 Zeichen lang sein.",
  "email-already-registered": "Diese E-Mail-Adresse ist bereits registriert.",
  "invalid-credentials": "E-Mail oder Passwort ungültig.",
};

// The English messages of the domain rules, in the order they are tried: a more specific pattern
// stands before a more general one that would match it as well. Names in quotes ('...') are
// captured so the German text can repeat them.
const DETAIL_PATTERNS: [RegExp, ErrorText][] = [
  // Conference: lifecycle
  [/^Conference has already been deleted/, "Die Konferenz wurde bereits gelöscht."],
  [
    /^Conference cannot be deleted when status is/,
    "Nur Konferenzen im Status „Entwurf“ können gelöscht werden.",
  ],
  [
    /^Conference cannot be deleted because talks have already been submitted/,
    "Die Konferenz kann nicht gelöscht werden, weil bereits Talks eingereicht wurden.",
  ],
  [
    /without dates, venue and a complete address/,
    "Dafür müssen Datum, Veranstaltungsort und vollständige Adresse der Konferenz eingetragen sein.",
  ],
  [
    /without defined talk types/,
    "Für den Call for Speakers muss mindestens ein Talk-Typ definiert sein.",
  ],
  [
    /'ProgramPublished' status without at least one accepted talk/,
    "Das Programm kann erst veröffentlicht werden, wenn mindestens ein Talk angenommen ist.",
  ],
  [
    /All accepted talks must have a room and time slot assigned\. (\d+) talk/,
    (m) =>
      `Das Programm kann erst veröffentlicht werden, wenn alle angenommenen Talks einen Raum und einen Zeitslot haben. ${
        m[1] === "1" ? "Ein Talk ist" : `${m[1]} Talks sind`
      } noch nicht vollständig eingeplant.`,
  ],
  [
    /cannot be changed back from 'ProgramPublished'/,
    "Das veröffentlichte Programm lässt sich nicht zurücknehmen.",
  ],
  [
    /cannot be changed back to 'Draft' when talks have already been submitted/,
    "Der Status kann nicht auf „Entwurf“ zurückgesetzt werden, weil bereits Talks eingereicht wurden. Schließe stattdessen den Call for Speakers.",
  ],
  [/cannot be changed back from/, "Der Status lässt sich nur um einen Schritt zurücksetzen."],
  [
    /^Conference cannot be edited when status is '[^']*'\. The program has been published/,
    "Das Programm ist veröffentlicht; die Angaben der Konferenz lassen sich nicht mehr ändern.",
  ],
  [
    /^Conference cannot be edited when status is/,
    "Das lässt sich nur bei Konferenzen im Status „Entwurf“ ändern.",
  ],
  [/^Conference with id .* not found/, "Die Konferenz wurde nicht gefunden."],
  [/^You already have a conference named/, "Du hast bereits eine Konferenz mit diesem Namen."],

  // Conference: dates and call for speakers
  [
    /^The conference must not start in the past/,
    "Die Konferenz darf nicht in der Vergangenheit beginnen.",
  ],
  [
    /^The submission deadline must not be in the past/,
    "Die Einreichungsfrist darf nicht in der Vergangenheit liegen.",
  ],
  [
    /^The submission deadline must not be after the start of the conference/,
    "Die Einreichungsfrist darf nicht nach dem Beginn der Konferenz enden.",
  ],
  [
    /^Start and end must be provided together/,
    "Beginn und Ende der Konferenz müssen zusammen angegeben werden.",
  ],
  [
    /^End must not be before start/,
    "Das Ende der Konferenz darf nicht vor ihrem Beginn liegen.",
  ],
  [
    /^The conference cannot take these dates/,
    "Diese Termine sind nicht möglich: Zeitslots oder eingeplante Talks liegen außerhalb davon. Entferne die Zeitslots und plane die Talks aus, oder verschiebe sie.",
  ],
  [
    /^Dates, venue and a complete address cannot be removed/,
    "Datum, Veranstaltungsort und Adresse lassen sich nicht mehr entfernen, nachdem der Call for Speakers geöffnet wurde.",
  ],
  [/^The conference has no dates yet/, "Die Konferenz hat noch keine Termine. Lege zuerst ihr Datum fest."],

  // Conference: published program
  [
    /^The program has been published and can no longer be changed\. A talk in the program cannot be withdrawn/,
    "Der Talk gehört zum veröffentlichten Programm und kann nicht zurückgezogen werden.",
  ],
  [
    /^The program has been published and can no longer be changed/,
    "Das Programm ist veröffentlicht und lässt sich nicht mehr ändern.",
  ],

  // Conference: schedule
  [
    /^The slot is (\d+) minutes long, but the talk type '(.*)' needs (\d+) minutes/,
    (m) => `Der Zeitslot dauert ${m[1]} Minuten, der Talk-Typ „${m[2]}“ braucht aber ${m[3]} Minuten.`,
  ],
  [
    /^The talk has no time slot yet/,
    "Der Talk hat noch keinen Zeitslot. Plane ihn zuerst ein, bevor du ihm einen Raum zuweist.",
  ],
  [/^The talk is not scheduled/, "Der Talk ist nicht eingeplant."],
  [/^Only accepted talks can be scheduled/, "Nur angenommene Talks lassen sich einplanen."],
  [
    /^The room '(.*)' is already taken by another talk at this time/,
    (m) => `Der Raum „${m[1]}“ ist zu dieser Zeit bereits von einem anderen Talk belegt.`,
  ],
  [
    /^The time must lie within the days of the conference/,
    "Die Zeit muss innerhalb der Konferenztage liegen.",
  ],
  [/^Talk '.*' is not part of this conference/, "Der Talk gehört nicht zu dieser Konferenz."],

  // Conference: rooms
  [/^Room with id '.*' does not exist/, "Der Raum gibt es in dieser Konferenz nicht (mehr)."],
  [
    /^A room with the name '(.*)' already exists/,
    (m) => `Es gibt bereits einen Raum mit dem Namen „${m[1]}“.`,
  ],
  [
    /^The room '(.*)' is used by scheduled talks and cannot be renamed/,
    (m) =>
      `Der Raum „${m[1]}“ wird von eingeplanten Talks genutzt und lässt sich nicht umbenennen. Plane die Talks zuerst aus, oder ändere nur die Kapazität.`,
  ],
  [
    /^The room '(.*)' is used by scheduled talks and cannot be removed/,
    (m) =>
      `Der Raum „${m[1]}“ wird von eingeplanten Talks genutzt und lässt sich nicht entfernen. Plane die Talks zuerst aus.`,
  ],
  [
    /^The capacity must be between (\d+) and (\d+) people/,
    (m) => `Die Kapazität muss zwischen ${m[1]} und ${m[2]} Plätzen liegen.`,
  ],

  // Conference: time slots
  [/^A time slot must end after it starts/, "Ein Zeitslot muss nach seinem Beginn enden."],
  [/^A time slot with this start and end already exists/, "Diesen Zeitslot gibt es bereits."],
  [/^Time slot with id '.*' does not exist/, "Den Zeitslot gibt es nicht (mehr)."],
  [
    /^A time slot with scheduled talks cannot be removed/,
    "Ein Zeitslot mit eingeplanten Talks lässt sich nicht entfernen. Verschiebe die Talks zuerst in einen anderen Zeitslot.",
  ],

  // Conference: talk types
  [
    /^A talk type with the name '(.*)' already exists/,
    (m) => `Es gibt bereits einen Talk-Typ mit dem Namen „${m[1]}“.`,
  ],
  [
    /^The talk type '(.*)' cannot last (\d+) minutes/,
    (m) =>
      `Der Talk-Typ „${m[1]}“ kann nicht ${m[2]} Minuten dauern: Talks dieses Typs sind in kürzeren Zeitslots eingeplant.`,
  ],
  [
    /^The talk type '(.*)' is used by submitted talks and cannot be removed/,
    (m) => `Der Talk-Typ „${m[1]}“ wird von eingereichten Talks genutzt und lässt sich nicht löschen.`,
  ],
  [/^Talk type with id '.*' does not exist/, "Den Talk-Typ gibt es in dieser Konferenz nicht (mehr)."],
  [
    /^The duration must be between (\d+) and (\d+) minutes/,
    (m) => `Die Dauer muss zwischen ${m[1]} und ${m[2]} Minuten liegen.`,
  ],

  // Conference: decisions and reviews
  [
    /^The reason must not be longer than (\d+) characters/,
    (m) => `Die Begründung darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^The comment must not be longer than (\d+) characters/,
    (m) => `Der Kommentar darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^The rating must be between (\d+) and (\d+)/,
    (m) => `Die Bewertung muss zwischen ${m[1]} und ${m[2]} liegen.`,
  ],
  [
    /^The website must be an absolute http or https URL/,
    "Bitte gib eine vollständige Webadresse mit http:// oder https:// an.",
  ],

  // Speaker
  [
    /^A speaker profile already exists for this account/,
    "Für dieses Konto gibt es bereits ein Speaker-Profil.",
  ],
  [/^No speaker profile exists for this account/, "Lege zuerst dein Speaker-Profil an."],
  [/^Speaker with id .* not found/, "Das Speaker-Profil wurde nicht gefunden."],
  [
    /^A profile can have at most (\d+) further links/,
    (m) => `Ein Profil kann höchstens ${m[1]} weitere Links enthalten.`,
  ],
  [
    /^The company must not be longer than (\d+) characters/,
    (m) => `Die Firma darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^The biography must have a maximum of (\d+) characters/,
    (m) => `Die Biografie darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^A link must be an absolute http or https URL/,
    "Bitte gib einen vollständigen Link mit http:// oder https:// an.",
  ],
  [
    /^A link must not be longer than (\d+) characters/,
    (m) => `Ein Link darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^The search term must have at least (\d+) characters/,
    (m) => `Der Suchbegriff braucht mindestens ${m[1]} Zeichen.`,
  ],

  // Talk
  [/^The title must not be empty/, "Bitte gib einen Titel an."],
  [
    /^The title must have a maximum of (\d+) characters/,
    (m) => `Der Titel darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^The abstract must have a maximum of (\d+) characters/,
    (m) => `Das Abstract darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^The tag must have a maximum of (\d+) characters/,
    (m) => `Ein Tag darf höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [
    /^The notes for the organizer must not be longer than (\d+) characters/,
    (m) => `Die Hinweise dürfen höchstens ${m[1]} Zeichen lang sein.`,
  ],
  [/^Talk with id .* not found/, "Der Talk wurde nicht gefunden."],
  [/^Talk '.*' has been deleted and cannot be changed/, "Der Talk wurde gelöscht und lässt sich nicht mehr ändern."],
  [
    /^The talk cannot be (changed|deleted|withdrawn): it is part of a published conference program/,
    "Der Talk gehört zum veröffentlichten Programm einer Konferenz und kann nicht mehr geändert, gelöscht oder zurückgezogen werden.",
  ],
  [
    /^Speaker '.*' owns talk '.*' and cannot also be its co-speaker/,
    "Der Owner des Talks kann nicht zugleich Co-Speaker sein.",
  ],
  [/^Speaker '.*' is already a co-speaker of talk/, "Dieser Speaker ist bereits Co-Speaker des Talks."],
  [/^Speaker '.*' has already been invited to talk/, "Dieser Speaker wurde bereits zum Talk eingeladen."],
  [
    /^Talk '.*' already has the maximum of (\d+) co-speakers and invitations/,
    (m) => `Der Talk hat bereits die höchste Zahl von ${m[1]} Co-Speakern und Einladungen.`,
  ],
  [/^Speaker '.*' is not a co-speaker of talk/, "Dieser Speaker ist kein Co-Speaker des Talks."],
  [/^Speaker '.*' has not been invited to talk/, "Dieser Speaker ist nicht zum Talk eingeladen."],
  [/^No invitation to talk .* found/, "Für diesen Talk gibt es keine Einladung (mehr)."],
  [
    /^Talk '?[^' ]*'? has already been submitted to conference/,
    "Der Talk ist bei dieser Konferenz bereits eingereicht.",
  ],
  [
    /^Talk '?[^' ]*'? has not been submitted to conference/,
    "Der Talk ist bei dieser Konferenz nicht eingereicht.",
  ],
  [/^Speaker .* is not authorized to/, "Dazu fehlt dir die Berechtigung."],

  // Input that no form lets through, but a request can still carry
  [/^Value cannot be null or whitespace/, "Bitte fülle alle Pflichtfelder aus."],
  [/^(Page must be|PageSize must be)/, "Die Seitenangabe ist ungültig."],
];

const STATUS_TEXTS: Record<number, string> = {
  400: "Die Eingaben sind ungültig.",
  401: "Bitte melde dich an.",
  403: "Dazu fehlt dir die Berechtigung.",
  404: "Das wurde nicht gefunden.",
  409: "Das ist im aktuellen Zustand nicht möglich.",
};

const SERVER_ERROR_TEXT = "Auf dem Server ist ein Fehler aufgetreten. Bitte versuche es später erneut.";
const GENERAL_TEXT = "Etwas ist schiefgegangen. Bitte versuche es erneut.";

interface ErrorBody {
  errorCode?: unknown;
  detail?: unknown;
  message?: unknown;
  status?: unknown;
}

function asBody(error: unknown): ErrorBody {
  return typeof error === "object" && error !== null ? (error as ErrorBody) : {};
}

/** The stable `errorCode` the backend sent with a failure, when it sent one. */
export function apiErrorCode(error: unknown): string | undefined {
  const code = asBody(error).errorCode;
  return typeof code === "string" && code !== "" ? code : undefined;
}

/**
 * What to tell the user about a failed request: always a German sentence, never the backend's
 * English text. `error` is the error body of the API response (ProblemDetails, or the
 * registration's error response).
 */
export function apiErrorText(error: unknown): string {
  const body = asBody(error);

  const code = apiErrorCode(error);
  if (code !== undefined && code in ERROR_CODE_TEXTS) return ERROR_CODE_TEXTS[code];

  // .NET appends "(Parameter 'x')" to the message of an invalid argument.
  const detail = typeof body.detail === "string" ? body.detail.replace(/ \(Parameter '[^']*'\)$/, "") : "";
  if (detail !== "") {
    for (const [pattern, text] of DETAIL_PATTERNS) {
      const match = detail.match(pattern);
      if (match) return typeof text === "function" ? text(match) : text;
    }
  }

  const status = Number(body.status);
  if (status in STATUS_TEXTS) return STATUS_TEXTS[status];
  if (status >= 500) return SERVER_ERROR_TEXT;
  return GENERAL_TEXT;
}
