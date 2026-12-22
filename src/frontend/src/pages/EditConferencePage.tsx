import { useState, useEffect, type FormEvent } from "react";
import { useParams, useNavigate } from "react-router-dom";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout, Breadcrumbs } from "../shared/components/Layout";
import { useToast } from "../shared/components/useToast";
import { apiErrorText } from "../shared/lib/apiError";
import { todayUtc } from "../shared/lib/validation";

type ConferenceDetail = components["schemas"]["GetConferenceByIdDto"];

function toLocalDateTimeValue(isoString: string | null | undefined): string {
  if (!isoString) return "";
  // Convert ISO string to local datetime-local format (YYYY-MM-DDTHH:MM)
  const date = new Date(isoString);
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  const hours = String(date.getHours()).padStart(2, "0");
  const minutes = String(date.getMinutes()).padStart(2, "0");
  return `${year}-${month}-${day}T${hours}:${minutes}`;
}

const STATUS_ORDER = {
  Draft: 0,
  CallForSpeakers: 1,
  CallForSpeakersClosed: 2,
  ProgramPublished: 3,
} as const;

export default function EditConferencePage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { toast } = useToast();

  const [conference, setConference] = useState<ConferenceDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  // Form state
  const [name, setName] = useState("");
  const [start, setStart] = useState("");
  const [end, setEnd] = useState("");
  const [locationName, setLocationName] = useState("");
  const [street, setStreet] = useState("");
  const [city, setCity] = useState("");
  const [state, setState] = useState("");
  const [postalCode, setPostalCode] = useState("");
  const [country, setCountry] = useState("");
  const [description, setDescription] = useState("");
  const [website, setWebsite] = useState("");
  const [speakerNotes, setSpeakerNotes] = useState("");
  const [submissionDeadline, setSubmissionDeadline] = useState("");
  // What the conference had when it was loaded: a start or deadline that has passed since is only
  // a problem when it is changed.
  const [saved, setSaved] = useState({ start: "", deadline: "" });

  // The details stay editable until the program is published
  const isEditable =
    conference?.status &&
    STATUS_ORDER[conference.status as keyof typeof STATUS_ORDER] <
    STATUS_ORDER.ProgramPublished;

  // Once the call for speakers was opened, dates and address are complete and stay so
  const callOpened = conference?.status !== undefined && conference.status !== "Draft";

  // Both values share the same fixed-width format, so they compare correctly as strings.
  const endBeforeStart = start !== "" && end !== "" && end < start;
  // Start and end belong together: either both are set or both are empty.
  const onlyOneDateSet = (start === "") !== (end === "");
  const startInPast =
    start !== "" &&
    start !== saved.start &&
    new Date(start).toISOString().slice(0, 10) < todayUtc();
  const dateError = startInPast
    ? "Der Beginn darf nicht in der Vergangenheit liegen."
    : endBeforeStart
      ? "Das Enddatum darf nicht vor dem Startdatum liegen."
      : onlyOneDateSet
        ? "Start- und Enddatum müssen zusammen angegeben werden."
        : null;
  const deadlineError =
    submissionDeadline !== "" &&
    submissionDeadline !== saved.deadline &&
    new Date(submissionDeadline) < new Date()
      ? "Die Einreichungsfrist darf nicht in der Vergangenheit liegen."
      : submissionDeadline !== "" && start !== "" && new Date(submissionDeadline) > new Date(start)
        ? "Die Einreichungsfrist darf nicht nach dem Beginn der Konferenz liegen."
        : null;

  useEffect(() => {
    if (!id) return;
    apiClient
      .GET("/api/Conferences/{id}", { params: { path: { id } } })
      .then(({ data }) => {
        if (!data) return;
        setConference(data);
        setName(data.name);
        setStart(toLocalDateTimeValue(data.startDate));
        setEnd(toLocalDateTimeValue(data.endDate));
        setSaved({
          start: toLocalDateTimeValue(data.startDate),
          deadline: toLocalDateTimeValue(data.submissionDeadline),
        });
        setLocationName(data.locationName ?? "");
        setStreet(data.street ?? "");
        setCity(data.city ?? "");
        setState(data.state ?? "");
        setPostalCode(data.postalCode ?? "");
        setCountry(data.country ?? "");
        setDescription(data.description ?? "");
        setWebsite(data.website ?? "");
        setSpeakerNotes(data.speakerNotes ?? "");
        setSubmissionDeadline(toLocalDateTimeValue(data.submissionDeadline));
        setLoading(false);
      });
  }, [id]);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (!id || dateError || deadlineError) return;

    setSaving(true);
    const { error } = await apiClient.PUT("/api/Conferences/{id}/details", {
      params: { path: { id } },
      body: {
        name: name.trim(),
        start: start || null,
        end: end || null,
        locationName: locationName.trim() || null,
        street: street.trim() || null,
        city: city.trim() || null,
        state: state.trim() || null,
        postalCode: postalCode.trim() || null,
        country: country.trim() || null,
        description: description.trim() || null,
        website: website.trim() || null,
        speakerNotes: speakerNotes.trim() || null,
        submissionDeadline: submissionDeadline
          ? new Date(submissionDeadline).toISOString()
          : null,
      },
    });
    setSaving(false);

    if (error) {
      toast({
        title: "Speichern fehlgeschlagen.",
        description: apiErrorText(error),
        variant: "destructive",
      });
      return;
    }

    toast({ title: "Konferenzdetails gespeichert." });
    navigate(`/organizer/conferences/${id}`);
  }

  if (loading) {
    return (
      <PageLayout>
        <Skeleton className="mb-4 h-8 w-64" />
        <Skeleton className="h-96 w-full" />
      </PageLayout>
    );
  }

  if (!conference) {
    return (
      <PageLayout>
        <p className="text-destructive text-sm">Konferenz nicht gefunden.</p>
      </PageLayout>
    );
  }

  return (
    <PageLayout>
      <Breadcrumbs
        items={[
          { label: "Konferenzen", to: "/organizer/conferences" },
          { label: conference.name, to: `/organizer/conferences/${id}` },
          { label: "Bearbeiten" },
        ]}
      />

      <h1 className="mb-6 text-2xl font-semibold">Konferenz bearbeiten</h1>

      {!isEditable && (
        <div className="mb-6 rounded-md border border-amber-500 bg-amber-50 p-4 dark:bg-amber-950/30">
          <p className="text-sm text-amber-800 dark:text-amber-200">
            Diese Konferenz kann nicht mehr bearbeitet werden, da ihr Programm
            bereits veröffentlicht ist.
          </p>
        </div>
      )}

      <form onSubmit={handleSubmit} className="max-w-2xl space-y-6">
        {/* Name */}
        <div>
          <label htmlFor="name" className="mb-1 block text-sm font-medium">
            Name <span className="text-destructive">*</span>
          </label>
          <input
            id="name"
            type="text"
            required
            disabled={!isEditable}
            value={name}
            onChange={(e) => setName(e.target.value)}
            className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
          />
        </div>

        {/* Description and website */}
        <div>
          <label htmlFor="description" className="mb-1 block text-sm font-medium">
            Beschreibung
          </label>
          <textarea
            id="description"
            rows={4}
            maxLength={4000}
            disabled={!isEditable}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
          />
        </div>

        <div>
          <label htmlFor="website" className="mb-1 block text-sm font-medium">
            Webseite
          </label>
          <input
            id="website"
            type="url"
            maxLength={2048}
            placeholder="https://"
            disabled={!isEditable}
            value={website}
            onChange={(e) => setWebsite(e.target.value)}
            className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
          />
        </div>

        {/* Dates */}
        <div className="grid gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="start" className="mb-1 block text-sm font-medium">
              Startdatum
            </label>
            <input
              id="start"
              type="datetime-local"
              required={callOpened}
              disabled={!isEditable}
              max={end || undefined}
              value={start}
              onChange={(e) => setStart(e.target.value)}
              aria-invalid={dateError !== null}
              aria-describedby={dateError ? "date-range-error" : undefined}
              className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
            />
          </div>
          <div>
            <label htmlFor="end" className="mb-1 block text-sm font-medium">
              Enddatum
            </label>
            <input
              id="end"
              type="datetime-local"
              required={callOpened}
              disabled={!isEditable}
              min={start || undefined}
              value={end}
              onChange={(e) => setEnd(e.target.value)}
              aria-invalid={dateError !== null}
              aria-describedby={dateError ? "date-range-error" : undefined}
              className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
            />
          </div>
          {dateError && (
            <p
              id="date-range-error"
              role="alert"
              className="text-destructive text-sm sm:col-span-2"
            >
              {dateError}
            </p>
          )}
        </div>

        {/* Location */}
        <div>
          <label htmlFor="locationName" className="mb-1 block text-sm font-medium">
            Veranstaltungsort
          </label>
          <input
            id="locationName"
            type="text"
            required={callOpened}
            disabled={!isEditable}
            value={locationName}
            onChange={(e) => setLocationName(e.target.value)}
            className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
          />
        </div>

        <div>
          <label htmlFor="street" className="mb-1 block text-sm font-medium">
            Straße
          </label>
          <input
            id="street"
            type="text"
            required={callOpened}
            disabled={!isEditable}
            value={street}
            onChange={(e) => setStreet(e.target.value)}
            className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
          />
        </div>

        <div className="grid gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="city" className="mb-1 block text-sm font-medium">
              Stadt
            </label>
            <input
              id="city"
              type="text"
              required={callOpened}
              disabled={!isEditable}
              value={city}
              onChange={(e) => setCity(e.target.value)}
              className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
            />
          </div>
          <div>
            <label htmlFor="state" className="mb-1 block text-sm font-medium">
              Bundesland
            </label>
            <input
              id="state"
              type="text"
              required={callOpened}
              disabled={!isEditable}
              value={state}
              onChange={(e) => setState(e.target.value)}
              className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
            />
          </div>
        </div>

        <div className="grid gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="postalCode" className="mb-1 block text-sm font-medium">
              PLZ
            </label>
            <input
              id="postalCode"
              type="text"
              required={callOpened}
              disabled={!isEditable}
              value={postalCode}
              onChange={(e) => setPostalCode(e.target.value)}
              className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
            />
          </div>
          <div>
            <label htmlFor="country" className="mb-1 block text-sm font-medium">
              Land
            </label>
            <input
              id="country"
              type="text"
              required={callOpened}
              disabled={!isEditable}
              value={country}
              onChange={(e) => setCountry(e.target.value)}
              className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
            />
          </div>
        </div>

        {/* Call for Speakers */}
        <div>
          <label htmlFor="submissionDeadline" className="mb-1 block text-sm font-medium">
            Einreichungsfrist
          </label>
          <input
            id="submissionDeadline"
            type="datetime-local"
            disabled={!isEditable}
            value={submissionDeadline}
            onChange={(e) => setSubmissionDeadline(e.target.value)}
            aria-invalid={deadlineError !== null}
            aria-describedby={deadlineError ? "deadline-error" : undefined}
            className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
          />
          {deadlineError && (
            <p id="deadline-error" role="alert" className="text-destructive mt-1 text-sm">
              {deadlineError}
            </p>
          )}
        </div>

        <div>
          <label htmlFor="speakerNotes" className="mb-1 block text-sm font-medium">
            Hinweise für Speaker
          </label>
          <textarea
            id="speakerNotes"
            rows={4}
            maxLength={4000}
            disabled={!isEditable}
            value={speakerNotes}
            onChange={(e) => setSpeakerNotes(e.target.value)}
            className="border-input bg-background focus-visible:ring-ring w-full rounded-md border px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 disabled:cursor-not-allowed disabled:opacity-50"
          />
        </div>

        {/* Submit buttons */}
        <div className="flex gap-3">
          <button
            type="submit"
            disabled={saving || !isEditable || dateError !== null || deadlineError !== null}
            className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-10 items-center rounded-md px-4 text-sm font-medium disabled:cursor-not-allowed disabled:opacity-50"
          >
            {saving ? "Speichern..." : "Speichern"}
          </button>
          <button
            type="button"
            onClick={() => navigate(`/organizer/conferences/${id}`)}
            className="border-input hover:bg-accent inline-flex h-10 items-center rounded-md border px-4 text-sm font-medium"
          >
            Abbrechen
          </button>
        </div>
      </form>
    </PageLayout>
  );
}
