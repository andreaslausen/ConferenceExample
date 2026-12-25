namespace ConferenceExample.Conference.Persistence.IntegrationEventHandlers;

/// <summary>
/// The links of a speaker's profile as one list for the speaker replica: the web site first, then
/// the further links.
/// </summary>
internal static class SpeakerLinkList
{
    public static List<string> From(string? website, List<string>? links) =>
        (website is null ? [] : new List<string> { website }).Concat(links ?? []).ToList();
}
