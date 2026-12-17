using System.Net.Http.Headers;

namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// The handful of facts a scenario builds up as its Given steps run — who is signed in, which
/// conference and talk the following steps are about. Reqnroll creates one instance per scenario,
/// so binding classes for different bounded contexts can share it by taking it as a constructor
/// parameter instead of one step class reaching into another.
/// </summary>
public class ScenarioState(HttpClient httpClient)
{
    public string OrganizerToken { get; set; } = string.Empty;
    public string OtherOrganizerToken { get; set; } = string.Empty;
    public string SpeakerToken { get; set; } = string.Empty;
    public string OtherSpeakerToken { get; set; } = string.Empty;

    /// <summary>Speaker profile ids of the signed-in speakers, set once their profiles exist.</summary>
    public Guid SpeakerId { get; set; }
    public Guid OtherSpeakerId { get; set; }

    /// <summary>Further speakers (token and profile id) for scenarios that need more than two.</summary>
    public List<(string Token, Guid SpeakerId)> FurtherSpeakers { get; } = [];

    public Guid ConferenceId { get; set; }
    public Guid TalkTypeId { get; set; }

    /// <summary>Ids of the talk types of the conference, by name ("Session" is the one every conference starts with).</summary>
    public Dictionary<string, Guid> TalkTypeIds { get; } = [];
    public Guid TalkId { get; set; }

    /// <summary>Ids of the rooms added to the conference, by room name.</summary>
    public Dictionary<string, Guid> RoomIds { get; } = [];

    /// <summary>Ids of the time slots added to the conference, by slot start (as written in the scenario).</summary>
    public Dictionary<string, Guid> TimeSlotIds { get; } = [];

    /// <summary>The most recent response, for steps that assert on the status code.</summary>
    public HttpResponseMessage LastResponse { get; set; } = null!;

    public void SignInAsOrganizer() => SetBearerToken(OrganizerToken);

    public void SignInAsOtherOrganizer() => SetBearerToken(OtherOrganizerToken);

    public void SignInAsSpeaker() => SetBearerToken(SpeakerToken);

    public void SignInAsOtherSpeaker() => SetBearerToken(OtherSpeakerToken);

    public void SignInAsFurtherSpeaker(int number) =>
        SetBearerToken(FurtherSpeakers[number - 1].Token);

    public void SignOut() => httpClient.DefaultRequestHeaders.Authorization = null;

    private void SetBearerToken(string token) =>
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token
        );
}
