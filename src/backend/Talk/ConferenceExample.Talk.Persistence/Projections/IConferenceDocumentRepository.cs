namespace ConferenceExample.Talk.Persistence.Projections;

public interface IConferenceDocumentRepository
{
    Task Save(ConferenceDocument document);
    Task UpdateName(Guid conferenceId, string name, long version);
    Task UpdateDetails(
        Guid conferenceId,
        string name,
        DateTimeOffset? submissionDeadline,
        long version
    );
    Task UpdateStatus(Guid conferenceId, string status, bool programPublished, long version);
}
