import { TALK_LANGUAGES, TALK_LEVELS, type TalkDetailsValue } from "../lib/talkDetails";
import { ORGANIZER_NOTES_MAX_LENGTH } from "../lib/validation";

const FIELD =
  "border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 text-sm focus-visible:ring-2 focus-visible:outline-none";

/** The optional details of a talk: language, level and notes for the organizer. */
export function TalkDetailsFields({
  value,
  onChange,
  notesError,
}: {
  value: TalkDetailsValue;
  onChange: (value: TalkDetailsValue) => void;
  notesError: string | null;
}) {
  return (
    <>
      <div className="grid gap-4 sm:grid-cols-2">
        <div>
          <label htmlFor="language" className="mb-1.5 block text-sm font-medium">
            Sprache
          </label>
          <select
            id="language"
            value={value.language}
            onChange={(e) => onChange({ ...value, language: e.target.value })}
            className={`${FIELD} h-9`}
          >
            <option value="">Nicht angegeben</option>
            {TALK_LANGUAGES.map((l) => (
              <option key={l.value} value={l.value}>
                {l.label}
              </option>
            ))}
          </select>
        </div>
        <div>
          <label htmlFor="level" className="mb-1.5 block text-sm font-medium">
            Level
          </label>
          <select
            id="level"
            value={value.level}
            onChange={(e) => onChange({ ...value, level: e.target.value })}
            className={`${FIELD} h-9`}
          >
            <option value="">Nicht angegeben</option>
            {TALK_LEVELS.map((l) => (
              <option key={l.value} value={l.value}>
                {l.label}
              </option>
            ))}
          </select>
        </div>
      </div>

      <div>
        <label htmlFor="organizerNotes" className="mb-1.5 block text-sm font-medium">
          Hinweise an den Organizer
        </label>
        <textarea
          id="organizerNotes"
          value={value.organizerNotes}
          onChange={(e) => onChange({ ...value, organizerNotes: e.target.value })}
          rows={3}
          aria-invalid={notesError !== null}
          aria-describedby={notesError ? "organizerNotes-error" : undefined}
          className={`${FIELD} py-2`}
        />
        <p className="text-muted-foreground mt-1 text-right text-xs">
          {value.organizerNotes.trim().length} / {ORGANIZER_NOTES_MAX_LENGTH}
        </p>
        {notesError && (
          <p id="organizerNotes-error" role="alert" className="text-destructive text-sm">
            {notesError}
          </p>
        )}
      </div>
    </>
  );
}
