using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Persistence.IntegrationEvents;
using ConferenceExample.Conference.Persistence.IntegrationEvents.Published;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEventHandlers;

/// <summary>
/// Has the conference answer a speaker who asks for a submission back, and drops the talk from the
/// organizer's list of submissions and from the program if the conference gives it up. Not a handler
/// itself — each event has its own.
///
/// This happens in the order the talk's own events arrive, so a talk that is submitted again right
/// after it was withdrawn is registered after the cleanup, never before. Events are delivered at
/// least once: the aggregate answers a request only once, and the document is only removed while the
/// talk is not part of the conference.
/// </summary>
public class ConferenceTalkWithdrawal(
    IConferenceRepository conferenceRepository,
    IConferenceTalkDocumentRepository readModelRepository,
    IIntegrationEventPublisher publisher
)
{
    public async Task Apply(Guid conferenceId, Guid talkId, Guid requestId)
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(conferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            // The conference does not exist (any more), so it holds nothing and there is no
            // aggregate to answer from. Like a refused submission this is only an answer to the
            // Talk BC.
            await PublishWithdrawn(conferenceId, talkId, requestId);
            return;
        }

        var conference = conferenceResult.Value;
        var talk = new TalkId(new GuidV7(talkId));

        conference.WithdrawTalk(talk, new WithdrawalRequestId(new GuidV7(requestId)));
        await conferenceRepository.Save(conference);

        if (conference.Talks.All(t => t.Id != talk))
        {
            await readModelRepository.Delete(conferenceId, talkId);
        }
    }

    // The id is derived from the request: if it is delivered again, the answer is published only once.
    private Task PublishWithdrawn(Guid conferenceId, Guid talkId, Guid requestId) =>
        publisher.Publish(
            IntegrationEventSerializer.ToMessage(
                new SubmissionWithdrawnIntegrationEvent(conferenceId, talkId, requestId),
                conferenceId,
                // There is no conference stream this answer could have a version of.
                sourceVersion: -1,
                DateTimeOffset.UtcNow,
                DeterministicMessageId.From(
                    SubmissionWithdrawnIntegrationEvent.EventType,
                    requestId
                )
            )
        );
}
