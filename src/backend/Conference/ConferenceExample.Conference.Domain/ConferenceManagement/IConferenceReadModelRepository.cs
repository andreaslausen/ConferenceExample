using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Domain.ConferenceManagement;

public interface IConferenceReadModelRepository
{
    /// <summary>
    /// Returns the conference, or <c>Error.NotFound</c> when no such conference has been projected.
    /// </summary>
    Task<Result<ConferenceDetailsReadModel>> GetById(ConferenceId conferenceId);
    Task<(IReadOnlyList<ConferenceReadModel> Items, int TotalCount)> GetAll(
        PageRequest pageRequest
    );
    Task<(IReadOnlyList<ConferenceReadModel> Items, int TotalCount)> GetByOrganizerId(
        OrganizerId organizerId,
        PageRequest pageRequest
    );
}
