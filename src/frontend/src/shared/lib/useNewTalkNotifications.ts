import { useEffect, useState } from "react";
import apiClient from "../api/client";
import { TALK_NOTIFICATIONS_CHANGED } from "./talkNotifications";

const REFRESH_INTERVAL_MS = 30_000;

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

    void refresh();
    const interval = setInterval(refresh, REFRESH_INTERVAL_MS);
    window.addEventListener(TALK_NOTIFICATIONS_CHANGED, refresh);

    return () => {
      cancelled = true;
      clearInterval(interval);
      window.removeEventListener(TALK_NOTIFICATIONS_CHANGED, refresh);
    };
  }, [enabled, routeKey]);

  return enabled ? count : 0;
}
