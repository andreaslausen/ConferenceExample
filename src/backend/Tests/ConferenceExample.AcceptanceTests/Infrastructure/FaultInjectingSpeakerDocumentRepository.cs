using ConferenceExample.Conference.Persistence.Projections;

namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// The real repository, except that storing a speaker fails while
/// <see cref="SpeakerReplicationFault"/> is active.
/// </summary>
public class FaultInjectingSpeakerDocumentRepository(
    ISpeakerDocumentRepository inner,
    SpeakerReplicationFault fault
) : ISpeakerDocumentRepository
{
    public Task<SpeakerDocument?> GetById(Guid speakerId) => inner.GetById(speakerId);

    public Task Save(SpeakerDocument document) =>
        fault.IsActive
            ? Task.FromException(new InvalidOperationException("Simulated replication failure."))
            : inner.Save(document);
}
