using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application;

/// <summary>
/// The refusal for changes to a talk that a conference has accepted and published in its program.
/// </summary>
internal static class TalkInPublishedProgram
{
    public static Error Error(string change) =>
        ConferenceExample.Talk.Domain.Error.Conflict(
            $"The talk cannot be {change}: it is part of a published conference program.",
            ErrorCodes.TalkInPublishedProgram
        );
}
