namespace ConferenceExample.Talk.Application.GetTalkNotifications;

/// <summary>
/// What is new to the signed-in speaker: the number of submissions, over all talks they own or
/// co-speak, whose decision or schedule changed since they last looked at the talk, and the number
/// of invitations to co-speak a talk that they have not answered yet.
/// </summary>
public record GetTalkNotificationsDto(int NewCount, int InvitationCount = 0);
