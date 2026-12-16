namespace ConferenceExample.Conference.Application.UnscheduleTalk;

public record UnscheduleTalkCommand(Guid ConferenceId, Guid TalkId);
