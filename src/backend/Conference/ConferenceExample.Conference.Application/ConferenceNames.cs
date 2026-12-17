using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Application;

internal static class ConferenceNames
{
    public static Error AlreadyTaken(Text name) =>
        Error.Conflict(
            $"You already have a conference named '{name.Value.Trim()}'.",
            ErrorCodes.ConferenceNameTaken
        );
}
