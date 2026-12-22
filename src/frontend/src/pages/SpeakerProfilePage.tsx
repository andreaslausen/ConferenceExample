import { useState, useEffect, type FormEvent } from "react";
import apiClient from "../shared/api/client";
import type { components } from "../shared/api/openapi.d";
import { Skeleton } from "../shared/components/Skeleton";
import { PageLayout } from "../shared/components/Layout";
import { useToast } from "../shared/components/useToast";
import {
  COMPANY_MAX_LENGTH,
  LINK_MAX_LENGTH,
  MAX_ADDITIONAL_LINKS,
  companyError,
  linkError,
} from "../shared/lib/validation";

type Profile = components["schemas"]["GetMyProfileDto"];

function SkeletonForm() {
  return (
    <div className="max-w-lg space-y-4">
      <div className="space-y-1.5">
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-10 w-full" />
      </div>
      <div className="space-y-1.5">
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-10 w-full" />
      </div>
      <div className="space-y-1.5">
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-24 w-full" />
      </div>
    </div>
  );
}

interface FormState {
  firstName: string;
  lastName: string;
  biography: string;
  company: string;
  website: string;
  links: string[];
}

const EMPTY_FORM: FormState = {
  firstName: "",
  lastName: "",
  biography: "",
  company: "",
  website: "",
  links: [],
};

/** The form as the profile reads back: not stated is null. */
function stored(form: FormState) {
  const body = toBody(form);
  return { ...body, company: body.company ?? null, website: body.website ?? null };
}

const INPUT =
  "border-input bg-background ring-offset-background focus-visible:ring-ring flex h-10 w-full rounded-md border px-3 py-2 text-sm focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:outline-none";

/** The form as the API wants it: an empty company, web site or link means "not stated". */
function toBody(form: FormState) {
  return {
    firstName: form.firstName,
    lastName: form.lastName,
    biography: form.biography,
    company: form.company.trim() || undefined,
    website: form.website.trim() || undefined,
    links: form.links.map((link) => link.trim()).filter(Boolean),
  };
}

export default function SpeakerProfilePage() {
  const { toast } = useToast();
  const [profile, setProfile] = useState<Profile | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [form, setForm] = useState<FormState>(EMPTY_FORM);
  const [submitted, setSubmitted] = useState(false);
  const companyMessage = companyError(form.company);
  const websiteMessage = linkError(form.website);
  const linkMessages = form.links.map(linkError);
  const invalid =
    companyMessage !== null || websiteMessage !== null || linkMessages.some((m) => m !== null);

  useEffect(() => {
    apiClient.GET("/api/Speakers/profile").then(({ data }) => {
      if (data) {
        setProfile(data);
        setForm({
          firstName: data.firstName,
          lastName: data.lastName,
          biography: data.biography,
          company: data.company ?? "",
          website: data.website ?? "",
          links: data.links ?? [],
        });
      }
      setLoading(false);
    });
  }, []);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    if (invalid) return;
    setSaving(true);
    try {
      if (profile) {
        const { error } = await apiClient.PUT("/api/Speakers/profile", {
          body: toBody(form),
        });
        if (error) throw new Error();
        setProfile({ ...profile, ...stored(form) });
        toast({ title: "Profil gespeichert." });
      } else {
        const { data, error } = await apiClient.POST("/api/Speakers/profile", {
          body: toBody(form),
        });
        if (error || !data) throw new Error();
        setProfile({ id: data.speakerId, ...stored(form) });
        toast({ title: "Profil angelegt." });
      }
    } catch {
      toast({ title: "Fehler beim Speichern.", variant: "destructive" });
    } finally {
      setSaving(false);
    }
  }

  if (loading) {
    return (
      <PageLayout>
        <SkeletonForm />
      </PageLayout>
    );
  }

  return (
    <PageLayout>
      <h1 className="mb-6 text-2xl font-semibold">
        {profile ? "Profil bearbeiten" : "Profil anlegen"}
      </h1>
      <form onSubmit={handleSubmit} className="max-w-lg space-y-4">
        <div className="space-y-1.5">
          <label htmlFor="firstName" className="text-sm font-medium">
            Vorname
          </label>
          <input
            id="firstName"
            required
            value={form.firstName}
            onChange={(e) => setForm((f) => ({ ...f, firstName: e.target.value }))}
            className="border-input bg-background ring-offset-background focus-visible:ring-ring flex h-10 w-full rounded-md border px-3 py-2 text-sm focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:outline-none"
          />
        </div>

        <div className="space-y-1.5">
          <label htmlFor="lastName" className="text-sm font-medium">
            Nachname
          </label>
          <input
            id="lastName"
            required
            value={form.lastName}
            onChange={(e) => setForm((f) => ({ ...f, lastName: e.target.value }))}
            className="border-input bg-background ring-offset-background focus-visible:ring-ring flex h-10 w-full rounded-md border px-3 py-2 text-sm focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:outline-none"
          />
        </div>

        <div className="space-y-1.5">
          <label htmlFor="biography" className="text-sm font-medium">
            Biografie
          </label>
          <textarea
            id="biography"
            required
            rows={4}
            value={form.biography}
            onChange={(e) => setForm((f) => ({ ...f, biography: e.target.value }))}
            className="border-input bg-background ring-offset-background focus-visible:ring-ring flex w-full rounded-md border px-3 py-2 text-sm focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:outline-none"
          />
        </div>

        <div className="space-y-1.5">
          <label htmlFor="company" className="text-sm font-medium">
            Firma / Organisation
          </label>
          <input
            id="company"
            value={form.company}
            onChange={(e) => setForm((f) => ({ ...f, company: e.target.value }))}
            aria-invalid={submitted && companyMessage !== null}
            aria-describedby={submitted && companyMessage ? "company-error" : undefined}
            className={INPUT}
          />
          {submitted && companyMessage && (
            <p id="company-error" role="alert" className="text-destructive text-sm">
              {companyMessage}
            </p>
          )}
          <p className="text-muted-foreground text-right text-xs">
            {form.company.trim().length} / {COMPANY_MAX_LENGTH}
          </p>
        </div>

        <div className="space-y-1.5">
          <label htmlFor="website" className="text-sm font-medium">
            Website
          </label>
          <input
            id="website"
            type="text"
            inputMode="url"
            value={form.website}
            onChange={(e) => setForm((f) => ({ ...f, website: e.target.value }))}
            maxLength={LINK_MAX_LENGTH}
            placeholder="https://"
            aria-invalid={submitted && websiteMessage !== null}
            aria-describedby={submitted && websiteMessage ? "website-error" : undefined}
            className={INPUT}
          />
          {submitted && websiteMessage && (
            <p id="website-error" role="alert" className="text-destructive text-sm">
              {websiteMessage}
            </p>
          )}
        </div>

        <fieldset className="space-y-2">
          <legend className="text-sm font-medium">Weitere Links</legend>
          {form.links.map((link, index) => (
            <div key={index} className="space-y-1">
              <div className="flex gap-2">
                <input
                  aria-label={`Weiterer Link ${index + 1}`}
                  type="text"
                  inputMode="url"
                  value={link}
                  maxLength={LINK_MAX_LENGTH}
                  placeholder="https://"
                  onChange={(e) =>
                    setForm((f) => ({
                      ...f,
                      links: f.links.map((l, i) => (i === index ? e.target.value : l)),
                    }))
                  }
                  aria-invalid={submitted && linkMessages[index] !== null}
                  className={INPUT}
                />
                <button
                  type="button"
                  onClick={() =>
                    setForm((f) => ({ ...f, links: f.links.filter((_, i) => i !== index) }))
                  }
                  aria-label={`Weiteren Link ${index + 1} entfernen`}
                  className="border-input hover:bg-accent inline-flex h-10 shrink-0 items-center rounded-md border px-3 text-sm"
                >
                  Entfernen
                </button>
              </div>
              {submitted && linkMessages[index] && (
                <p role="alert" className="text-destructive text-sm">
                  {linkMessages[index]}
                </p>
              )}
            </div>
          ))}
          {form.links.length < MAX_ADDITIONAL_LINKS && (
            <button
              type="button"
              onClick={() => setForm((f) => ({ ...f, links: [...f.links, ""] }))}
              className="border-input hover:bg-accent inline-flex h-9 items-center rounded-md border px-3 text-sm"
            >
              Link hinzufügen
            </button>
          )}
        </fieldset>

        <button
          type="submit"
          disabled={saving}
          className="bg-primary text-primary-foreground hover:bg-primary/90 inline-flex h-10 items-center rounded-md px-4 text-sm font-medium disabled:pointer-events-none disabled:opacity-50"
        >
          {saving ? "Speichern…" : "Speichern"}
        </button>
      </form>
    </PageLayout>
  );
}
