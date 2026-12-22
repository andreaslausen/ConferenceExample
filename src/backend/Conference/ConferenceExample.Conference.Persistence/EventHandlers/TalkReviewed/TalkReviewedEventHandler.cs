using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkReviewed;

/// <summary>
/// Keeps the organizer's rating and comment on the conference's view of the talk. Each review
/// replaces the previous one as a whole.
/// </summary>
public class TalkReviewedEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkReviewedEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);

        return updater.Apply(storedEvent, document =>
        {
            document.Rating = payload?.Rating;
            document.ReviewComment = payload?.Comment;
        });
    }

    private record Payload(int? Rating, string? Comment);
}
