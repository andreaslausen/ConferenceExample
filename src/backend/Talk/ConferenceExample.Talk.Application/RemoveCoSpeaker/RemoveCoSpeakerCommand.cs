namespace ConferenceExample.Talk.Application.RemoveCoSpeaker;

public record RemoveCoSpeakerCommand(Guid TalkId, Guid CoSpeakerId);
