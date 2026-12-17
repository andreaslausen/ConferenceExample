using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.ReviewTalk;

public interface IReviewTalkCommandHandler : IHandler<ReviewTalkCommand, Result>;
