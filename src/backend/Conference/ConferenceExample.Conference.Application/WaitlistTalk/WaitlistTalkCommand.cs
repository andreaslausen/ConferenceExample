namespace ConferenceExample.Conference.Application.WaitlistTalk;

public record WaitlistTalkCommand(Guid ConferenceId, Guid TalkId);
