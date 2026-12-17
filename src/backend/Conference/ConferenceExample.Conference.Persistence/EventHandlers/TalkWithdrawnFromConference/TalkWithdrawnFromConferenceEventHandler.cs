using System.Text.Json;
using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkWithdrawnFromConference;

/// <summary>
/// Receives the Talk BC's news that a speaker took a submission back: has the conference drop the
/// talk and removes it from the organizer's list of submissions and from the program.
///
/// Both happen here, in the order the talk's own events arrive, so a talk that is submitted again
/// right after it was withdrawn is registered after this handler has cleaned up, never before.
/// Events are delivered at least once, and a submission the conference turned away was never
/// registered, so there may be nothing to take out; the aggregate then raises nothing and the
/// cleanup is harmless.
/// </summary>
public class TalkWithdrawnFromConferenceEventHandler(
    IConferenceRepository conferenceRepository,
    IConferenceTalkDocumentRepository readModelRepository
) : ITalkWithdrawnFromConferenceEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(payload.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            // The conference is gone, and with it everything it held.
            return;
        }

        var conference = conferenceResult.Value;

        // The Talk BC raised this on the talk's own stream, so the aggregate id is the talk.
        var talk = new TalkId(new GuidV7(storedEvent.AggregateId));

        try
        {
            conference.WithdrawTalk(talk);
        }
        catch (DomainException)
        {
            // The talk is in a published program, which no longer changes. The Talk BC refuses such
            // a withdrawal itself; this is only reached if the publication crossed it. Failing
            // would only retry the delivery for ever.
            return;
        }

        await conferenceRepository.Save(conference);

        await readModelRepository.Delete(payload.ConferenceId, storedEvent.AggregateId);
    }

    private record Payload(Guid ConferenceId);
}
