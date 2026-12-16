namespace ConferenceExample.Talk.Persistence.Projections;

/// <summary>
/// The names of the Conference BC's statuses that the Talk BC cares about. They mirror
/// <c>ConferenceStatus</c>, which Talk.Persistence must not reference (bounded context isolation,
/// enforced by TalkDependencyRules), so <c>nameof</c> is not possible here.
/// </summary>
internal static class ConferenceStatusNames
{
    public const string CallForSpeakersClosed = "CallForSpeakersClosed";
    public const string ProgramPublished = "ProgramPublished";
}
