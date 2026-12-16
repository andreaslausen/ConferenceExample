namespace ConferenceExample.Talk.Application.WithdrawTalkSubmission;

public record WithdrawTalkSubmissionCommand(Guid TalkId, Guid ConferenceId);
