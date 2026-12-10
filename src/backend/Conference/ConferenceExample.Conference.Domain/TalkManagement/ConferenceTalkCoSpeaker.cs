namespace ConferenceExample.Conference.Domain.TalkManagement;

/// <summary>
/// A co-speaker of a submitted talk, with the name and biography frozen when the submission was
/// registered.
/// </summary>
public record ConferenceTalkCoSpeaker(
    Guid SpeakerId,
    string FirstName,
    string LastName,
    string Biography
);
