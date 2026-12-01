using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Domain.ConferenceManagement;

public interface IConferenceRepository
{
    Task<Result<Conference>> GetById(ConferenceId id);
    Task Save(Conference conference);
}
