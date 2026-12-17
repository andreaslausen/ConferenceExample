namespace ConferenceExample.Conference.Application.ReviewTalk;

public record ReviewTalkCommand(Guid ConferenceId, Guid TalkId, int? Rating, string? Comment);
