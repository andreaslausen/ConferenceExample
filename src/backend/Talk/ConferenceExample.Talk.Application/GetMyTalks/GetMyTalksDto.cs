namespace ConferenceExample.Talk.Application.GetMyTalks;

/// <summary>
/// A talk the signed-in speaker owns or co-speaks. <c>IsOwner</c> tells them which — only the owner
/// may edit, delete, submit or manage co-speakers. <c>Submissions</c> says what became of the
/// talk at each conference; like the submission history it is only filled in for the owner.
/// </summary>
public record GetMyTalksDto(
    Guid Id,
    string Title,
    string Abstract,
    Guid SpeakerId,
    IReadOnlyList<Guid> CoSpeakerIds,
    bool IsOwner,
    IReadOnlyList<string> Tags,
    int SubmissionCount,
    IReadOnlyList<GetMyTalksSubmissionDto> Submissions
);
