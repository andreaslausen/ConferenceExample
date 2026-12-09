namespace ConferenceExample.Talk.Application.AddCoSpeaker;

public record AddCoSpeakerCommand(Guid TalkId, Guid CoSpeakerId);
