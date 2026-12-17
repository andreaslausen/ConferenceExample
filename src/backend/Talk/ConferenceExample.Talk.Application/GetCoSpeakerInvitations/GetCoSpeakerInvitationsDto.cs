namespace ConferenceExample.Talk.Application.GetCoSpeakerInvitations;

/// <summary>
/// A talk the signed-in speaker has been invited to co-speak, and has not answered yet. Enough of
/// the talk to decide; <c>OwnerSpeakerId</c> is the speaker who invited them (the name is the
/// Speaker BC's, to be looked up by id).
/// </summary>
public record GetCoSpeakerInvitationsDto(
    Guid TalkId,
    string Title,
    string Abstract,
    Guid OwnerSpeakerId
);
