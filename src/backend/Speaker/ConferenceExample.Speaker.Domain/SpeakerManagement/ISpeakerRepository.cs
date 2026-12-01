namespace ConferenceExample.Speaker.Domain.SpeakerManagement;

public interface ISpeakerRepository
{
    Task<Result<Speaker>> GetById(SpeakerId speakerId);

    Task Save(Speaker speaker);
}
