using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Persistence.IntegrationEvents.Published;
using ConferenceExample.EventStore;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents;

/// <summary>
/// The one place that decides what the Conference BC tells the other contexts: it turns the domain
/// events about to be stored into integration events. What is not translated here stays private,
/// such as the organizer's review of a talk.
///
/// The answers about one submission follow the domain event that raised them. The conference's
/// master data and a talk's schedule are told as they are after all the changes, once, however many
/// domain events it took to get there.
/// </summary>
public static class ConferenceIntegrationEventTranslator
{
    /// <param name="conference">The aggregate with the new events already applied.</param>
    /// <param name="events">The new domain events, in the order they were raised.</param>
    /// <param name="storedVersion">The stream version before these events.</param>
    public static IReadOnlyList<StoredEvent> Translate(
        ConferenceAggregate conference,
        IReadOnlyList<IDomainEvent> events,
        long storedVersion
    )
    {
        var messages = new List<StoredEvent>();
        (IDomainEvent Event, long Version)? masterDataChange = null;
        var scheduleChanges = new Dictionary<Guid, (IDomainEvent Event, long Version)>();

        for (var i = 0; i < events.Count; i++)
        {
            var version = storedVersion + i + 1;

            switch (events[i])
            {
                case ConferenceCreatedEvent
                or ConferenceRenamedEvent
                or ConferenceDetailsUpdatedEvent
                or ConferenceStatusChangedEvent:
                    masterDataChange = (events[i], version);
                    break;
                case TalkScheduledEvent e:
                    scheduleChanges[e.TalkId] = (e, version);
                    break;
                case TalkAssignedToRoomEvent e:
                    scheduleChanges[e.TalkId] = (e, version);
                    break;
                case TalkUnscheduledEvent e:
                    scheduleChanges[e.TalkId] = (e, version);
                    break;
                case TalkSubmissionRegisteredEvent e:
                    messages.Add(
                        Message(
                            new SubmissionRegisteredIntegrationEvent(
                                e.AggregateId,
                                e.TalkId,
                                Required(e.SubmissionVersion, e)
                            ),
                            e,
                            version
                        )
                    );
                    break;
                case TalkSubmissionRejectedEvent e:
                    messages.Add(
                        Message(
                            new SubmissionRejectedIntegrationEvent(
                                e.AggregateId,
                                e.TalkId,
                                Required(e.SubmissionVersion, e),
                                e.Reason,
                                e.ReasonCode ?? throw Incomplete(e)
                            ),
                            e,
                            version
                        )
                    );
                    break;
                case TalkAcceptedEvent e:
                    messages.Add(
                        Decision(conference, e, e.TalkId, TalkStatus.Accepted, null, version)
                    );
                    break;
                case TalkRejectedEvent e:
                    messages.Add(
                        Decision(conference, e, e.TalkId, TalkStatus.Rejected, e.Reason, version)
                    );
                    break;
                case TalkWaitlistedEvent e:
                    messages.Add(
                        Decision(conference, e, e.TalkId, TalkStatus.Waitlisted, null, version)
                    );
                    break;
                case TalkSubmissionWithdrawnEvent e:
                    messages.Add(
                        Message(
                            new SubmissionWithdrawnIntegrationEvent(
                                e.AggregateId,
                                e.TalkId,
                                Required(e.RequestId, e)
                            ),
                            e,
                            version
                        )
                    );
                    break;
                case TalkWithdrawalRefusedEvent e:
                    messages.Add(
                        Message(
                            new WithdrawalRefusedIntegrationEvent(
                                e.AggregateId,
                                e.TalkId,
                                e.RequestId
                            ),
                            e,
                            version
                        )
                    );
                    break;
            }
        }

        if (masterDataChange is var (change, changeVersion))
        {
            messages.Add(
                Message(
                    new ConferenceChangedIntegrationEvent(
                        change.AggregateId,
                        conference.Name.Value,
                        conference.Status.ToString(),
                        conference.SubmissionDeadline
                    ),
                    change,
                    changeVersion
                )
            );
        }

        foreach (var (talkId, (scheduled, version)) in scheduleChanges)
        {
            var talk = TalkOf(conference, talkId);
            messages.Add(
                Message(
                    new SubmissionScheduleChangedIntegrationEvent(
                        scheduled.AggregateId,
                        talkId,
                        SubmissionOf(talk, scheduled),
                        talk.Slot?.Start,
                        talk.Slot?.End,
                        talk.Room?.Name.Value
                    ),
                    scheduled,
                    version
                )
            );
        }

        // Messages of one conference are delivered in version order.
        return [.. messages.OrderBy(m => m.Version)];
    }

    private static StoredEvent Decision(
        ConferenceAggregate conference,
        IDomainEvent domainEvent,
        Guid talkId,
        TalkStatus decision,
        string? reason,
        long version
    ) =>
        Message(
            new SubmissionDecidedIntegrationEvent(
                domainEvent.AggregateId,
                talkId,
                SubmissionOf(TalkOf(conference, talkId), domainEvent),
                decision.ToString(),
                reason
            ),
            domainEvent,
            version
        );

    private static Talk TalkOf(ConferenceAggregate conference, Guid talkId) =>
        conference.Talks.Single(t => t.Id.Value == (GuidV7)talkId);

    private static long SubmissionOf(Talk talk, IDomainEvent source) =>
        Required(talk.Submission?.Value, source);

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
            GuidV7.NewGuid()
        );

    // Optional on the domain events only because older stored events lack them; a new one has them.
    private static T Required<T>(T? value, IDomainEvent source)
        where T : struct => value ?? throw Incomplete(source);

    private static InvalidOperationException Incomplete(IDomainEvent source) =>
        new($"{source.GetType().Name} of {source.AggregateId} is incomplete.");
}
