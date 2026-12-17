using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.WithdrawTalkSubmission;

public interface IWithdrawTalkSubmissionCommandHandler
    : IHandler<WithdrawTalkSubmissionCommand, Result>;
