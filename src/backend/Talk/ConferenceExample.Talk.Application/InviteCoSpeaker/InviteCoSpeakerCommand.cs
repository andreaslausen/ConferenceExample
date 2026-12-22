namespace ConferenceExample.Talk.Application.InviteCoSpeaker;

public record InviteCoSpeakerCommand(Guid TalkId, Guid CoSpeakerId);
