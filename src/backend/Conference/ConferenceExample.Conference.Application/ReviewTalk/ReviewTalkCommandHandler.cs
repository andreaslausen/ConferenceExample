using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.ReviewTalk;

public class ReviewTalkCommandHandler(
    IConferenceRepository conferenceRepository,
    ICurrentUserService currentUserService
) : IReviewTalkCommandHandler
{
    public async Task<Result> Handle(ReviewTalkCommand command)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(command.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        var currentUserId = currentUserService.GetCurrentUserId();
        var currentOrganizerId = new OrganizerId(new GuidV7(currentUserId));

        // 404, not 403: non-disclosure, see ADR-7 — a non-organizer must not learn that this
        // conference exists or who owns it.
        if (conference.OrganizerId.Value != currentOrganizerId.Value)
        {
            return Error.NotFound($"Conference with id {conference.Id.Value} not found.");
        }

        // A rating outside 1 to 5 or too long a comment is an ArgumentException (400), as for the
        // other inputs.
        var rating = ReviewRating.FromOptional(command.Rating);
        var comment = ReviewComment.FromOptional(command.Comment);
        conference.ReviewTalk(new TalkId(new GuidV7(command.TalkId)), rating, comment);
        await conferenceRepository.Save(conference);

        return Result.Success();
    }
}
