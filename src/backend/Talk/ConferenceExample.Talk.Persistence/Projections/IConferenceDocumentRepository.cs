namespace ConferenceExample.Talk.Persistence.Projections;

public interface IConferenceDocumentRepository
{
    /// <summary>Takes over the document, unless the copy there is as new or newer.</summary>
    Task Save(ConferenceDocument document);
}
