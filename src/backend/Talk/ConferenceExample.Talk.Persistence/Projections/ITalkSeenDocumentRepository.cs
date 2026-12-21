namespace ConferenceExample.Talk.Persistence.Projections;

public interface ITalkSeenDocumentRepository
{
    /// <summary>Stores the document unless one for this speaker and talk exists already.</summary>
    Task Save(TalkSeenDocument document);

    /// <summary>Replaces the stored document if it has a lower version.</summary>
    Task Update(TalkSeenDocument document);
}
