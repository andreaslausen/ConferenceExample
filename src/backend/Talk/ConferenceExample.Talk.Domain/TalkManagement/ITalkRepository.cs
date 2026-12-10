namespace ConferenceExample.Talk.Domain.TalkManagement;

public interface ITalkRepository
{
    Task<Result<Talk>> GetById(TalkId id);

    Task Save(Talk talk);
}
