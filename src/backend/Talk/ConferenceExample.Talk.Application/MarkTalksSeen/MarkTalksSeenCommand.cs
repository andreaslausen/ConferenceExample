namespace ConferenceExample.Talk.Application.MarkTalksSeen;

public record MarkTalksSeenCommand(IReadOnlyList<Guid> TalkIds);
