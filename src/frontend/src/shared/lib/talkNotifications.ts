import apiClient from "../api/client";

/** Fired after the speaker has seen their talks or answered an invitation, so the badge in the navigation can refresh. */
export const TALK_NOTIFICATIONS_CHANGED = "talk-notifications-changed";

/** Tells the API that the speaker has looked at these talks, so their news no longer counts as new. */
export async function markTalksSeen(talkIds: string[]) {
  if (talkIds.length === 0) return;

  const { error } = await apiClient.POST("/api/Talks/seen", { body: { talkIds } });
  if (!error) window.dispatchEvent(new Event(TALK_NOTIFICATIONS_CHANGED));
}
