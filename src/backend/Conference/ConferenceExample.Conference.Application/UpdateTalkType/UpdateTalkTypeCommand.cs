namespace ConferenceExample.Conference.Application.UpdateTalkType;

public record UpdateTalkTypeCommand(
    Guid ConferenceId,
    Guid TalkTypeId,
    string Name,
    int DurationInMinutes
);
