namespace ConferenceExample.Talk.Application.MarkTalksSeen;

public record MarkTalksSeenDto(IReadOnlyList<Guid> TalkIds);
