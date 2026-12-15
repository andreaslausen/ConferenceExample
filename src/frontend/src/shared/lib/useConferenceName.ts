import { useEffect, useState } from "react";
import apiClient from "../api/client";

/** Loads the conference name for breadcrumbs; returns `fallback` until it is available. */
export function useConferenceName(id: string | undefined, fallback = "Konferenz"): string {
  const [name, setName] = useState<string | null>(null);

  useEffect(() => {
    if (!id) return;
    let cancelled = false;
    apiClient.GET("/api/Conferences/{id}", { params: { path: { id } } }).then(({ data }) => {
      if (!cancelled) setName(data?.name ?? null);
    });
    return () => {
      cancelled = true;
    };
  }, [id]);

  return name ?? fallback;
}
