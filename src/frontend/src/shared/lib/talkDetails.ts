// The choices of a talk's language and level as the API names them, with their German labels.

export const TALK_LANGUAGES = [
  { value: "German", label: "Deutsch" },
  { value: "English", label: "Englisch" },
] as const;

export const TALK_LEVELS = [
  { value: "Beginner", label: "Einsteiger" },
  { value: "Intermediate", label: "Fortgeschritten" },
  { value: "Expert", label: "Experte" },
] as const;

export function languageLabel(value: string | null | undefined): string | null {
  return TALK_LANGUAGES.find((l) => l.value === value)?.label ?? null;
}

export function levelLabel(value: string | null | undefined): string | null {
  return TALK_LEVELS.find((l) => l.value === value)?.label ?? null;
}

/** An empty choice or text means "not stated", which the API takes as nothing at all. */
export function optionalValue(value: string): string | undefined {
  return value.trim() === "" ? undefined : value.trim();
}

/** The optional details of a talk as a form holds them; an empty text means "not stated". */
export interface TalkDetailsValue {
  language: string;
  level: string;
  organizerNotes: string;
}

export const EMPTY_TALK_DETAILS: TalkDetailsValue = {
  language: "",
  level: "",
  organizerNotes: "",
};
