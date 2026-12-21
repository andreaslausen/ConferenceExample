using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Domain.TalkManagement;

/// <summary>
/// Ties the conference's answer to the speaker's request for a submission, so that each request is
/// answered once and a repeated answer cannot take back a later submission.
/// </summary>
public record WithdrawalRequestId(GuidV7 Value);
