using ConferenceExample.Conference.Domain.TalkManagement;

namespace ConferenceExample.Conference.Application.GetConferenceProgram;

/// <summary>
/// What belongs in a published program: accepted talks that have a time. Shared by the program
/// and its calendar export, so both always list the same talks.
/// </summary>
internal static class ProgramTalks
{
    public static IEnumerable<ConferenceTalkReadModel> From(
        IEnumerable<ConferenceTalkReadModel> talks
    ) =>
        talks.Where(t =>
            t.Status == nameof(TalkStatus.Accepted) && t.SlotStart.HasValue && t.SlotEnd.HasValue
        );

    /// <summary>The full name of a speaker; empty when the profile is unknown.</summary>
    public static string FullName(string firstName, string lastName) =>
        $"{firstName} {lastName}".Trim();
}
