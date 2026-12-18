namespace ConferenceExample.Conference.Application.UpdateTalkType;

/// <summary>The talk type as it is to be: name and duration are replaced as a whole.</summary>
public record UpdateTalkTypeDto(string Name, int DurationInMinutes);
