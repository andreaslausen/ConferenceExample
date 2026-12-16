using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Domain.ConferenceManagement;

/// <summary>
/// Answers whether an organizer already has a conference of a given name. Names are unique per
/// organizer, ignoring case and surrounding white space; the aggregate cannot see its
/// siblings, so the command handlers that name a conference ask this lookup. An identity index,
/// not a read model (hence not a <c>*ReadModelRepository</c>, which command handlers must not use).
/// </summary>
/// <remarks>
/// It is fed by the same projection as the read models and therefore lags behind the event store
/// by the moment the outbox needs to deliver an event: two requests that name conferences alike
/// within that moment can both succeed.
/// </remarks>
public interface IConferenceNameLookup
{
    /// <param name="except">A conference to leave out, so renaming a conference to its own name is not a clash.</param>
    Task<bool> IsTaken(OrganizerId organizerId, Text name, ConferenceId? except = null);
}
