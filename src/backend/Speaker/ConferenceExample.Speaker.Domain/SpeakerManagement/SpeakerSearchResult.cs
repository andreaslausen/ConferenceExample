namespace ConferenceExample.Speaker.Domain.SpeakerManagement;

/// <summary>
/// A hit of the speaker search: just enough to recognise and pick a speaker — no biography, no
/// account id.
/// </summary>
public record SpeakerSearchResult(Guid Id, string FirstName, string LastName);
