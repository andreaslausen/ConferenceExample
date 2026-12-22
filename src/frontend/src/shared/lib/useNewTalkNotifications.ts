import { useEffect, useState } from "react";
import apiClient from "../api/client";
import { TALK_NOTIFICATIONS_CHANGED } from "./talkNotifications";

const REFRESH_INTERVAL_MS = 30_000;
// Having seen a talk is projected from an event, so the count follows a moment after the request.
const PROJECTION_DELAY_MS = 1_000;

/**
 * How much the speaker has not yet looked at: submissions of their talks that were decided or
 * rescheduled since they last looked at the talk, plus the open invitations to be a co-speaker.
 * Refreshed when the route changes, after the speaker has seen their talks, and
 * every half minute. A speaker without a profile has no talks and gets 0.
 */
export function useNewTalkNotifications(enabled: boolean, routeKey: string): number {
  const [count, setCount] = useState(0);

  useEffect(() => {
    if (!enabled) return;
    let cancelled = false;

    async function refresh() {
      const { data } = await apiClient.GET("/api/Talks/notifications");
      if (!cancelled) setCount(Number(data?.newCount ?? 0) + Number(data?.invitationCount ?? 0));
    }

    let delayed: ReturnType<typeof setTimeout> | undefined;
    function refreshAfterProjection() {
      clearTimeout(delayed);
      delayed = setTimeout(refresh, PROJECTION_DELAY_MS);
    }

    void refresh();
    const interval = setInterval(refresh, REFRESH_INTERVAL_MS);
    window.addEventListener(TALK_NOTIFICATIONS_CHANGED, refreshAfterProjection);

    return () => {
      cancelled = true;
      clearInterval(interval);
      clearTimeout(delayed);
      window.removeEventListener(TALK_NOTIFICATIONS_CHANGED, refreshAfterProjection);
    };
  }, [enabled, routeKey]);

  return enabled ? count : 0;
}
