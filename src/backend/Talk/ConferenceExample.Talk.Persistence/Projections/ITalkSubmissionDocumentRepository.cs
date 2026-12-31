namespace ConferenceExample.Talk.Persistence.Projections;

public interface ITalkSubmissionDocumentRepository
{
    Task<TalkSubmissionDocument?> Get(Guid talkId, Guid conferenceId);
    Task Save(TalkSubmissionDocument document);

    /// <summary>
    /// Replaces the document, provided nobody else has changed it since it was read
    /// (<see cref="TalkSubmissionDocument.Revision"/>).
    /// </summary>
    /// <exception cref="ConferenceExample.EventStore.ConcurrencyException">
    /// It was changed in between. Let it pass, so that the delivery is retried.
    /// </exception>
    Task Update(TalkSubmissionDocument document);
}
