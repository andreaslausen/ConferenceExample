using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Domain.ConferenceManagement;

public interface IConferenceReadModelRepository
{
    /// <summary>
    /// Returns the conference, or <c>Error.NotFound</c> when no such conference has been projected.
    /// </summary>
    Task<Result<ConferenceDetailsReadModel>> GetById(ConferenceId conferenceId);

    /// <summary>
    /// Returns the conferences that are visible to everyone (everything past Draft), optionally only
    /// those in the given status.
    /// </summary>
    Task<(IReadOnlyList<ConferenceReadModel> Items, int TotalCount)> GetAll(
        PageRequest pageRequest,
        ConferenceStatus? status = null
    );
    Task<(IReadOnlyList<ConferenceReadModel> Items, int TotalCount)> GetByOrganizerId(
        OrganizerId organizerId,
        PageRequest pageRequest
    );
}
