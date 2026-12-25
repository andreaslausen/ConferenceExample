using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Published;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents;

/// <summary>
/// The one place that decides what the Talk BC tells the other contexts: it turns the domain events
/// about to be stored into integration events. Only what a conference has to act on leaves the
/// context; editing a talk or its co-speakers does not.
/// </summary>
public static class TalkIntegrationEventTranslator
{
    /// <param name="events">The new domain events, in the order they were raised.</param>
    /// <param name="storedVersion">The stream version before these events.</param>
    public static IReadOnlyList<StoredEvent> Translate(
        IReadOnlyList<IDomainEvent> events,
        long storedVersion
    )
    {
        var messages = new List<StoredEvent>();

        for (var i = 0; i < events.Count; i++)
        {
            var version = storedVersion + i + 1;

            switch (events[i])
            {
                case TalkSubmittedToConferenceEvent e:
                    messages.Add(
                        Message(
                            new TalkSubmittedIntegrationEvent(
                                e.AggregateId,
                                e.ConferenceId,
                                e.TalkTypeId,
                                version,
                                e.OccurredAt,
                                e.SpeakerId,
                                e.CoSpeakerIds,
                                e.Title,
                                e.Abstract,
                                e.Tags,
                                e.Language,
                                e.Level,
                                e.OrganizerNotes
                            ),
                            e,
                            version
                        )
                    );
                    break;
                case TalkWithdrawalRequestedEvent e:
                    messages.Add(
                        Message(
                            new SubmissionWithdrawalRequestedIntegrationEvent(
                                e.AggregateId,
                                e.ConferenceId,
                                e.RequestId
                            ),
                            e,
                            version
                        )
                    );
                    break;
            }
        }

        return messages;
    }

    private static StoredEvent Message<TEvent>(
        TEvent integrationEvent,
        IDomainEvent source,
        long version
    )
        where TEvent : IIntegrationEvent =>
        IntegrationEventSerializer.ToMessage(
            integrationEvent,
            source.AggregateId,
            version,
            source.OccurredAt,
            GuidV7.NewGuid().Value
        );
}
