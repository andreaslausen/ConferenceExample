using ConferenceExample.Conference.Application.GetConferenceProgram;
using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceProgramCalendar;

public class GetConferenceProgramCalendarQueryHandler(
    IConferenceTalkReadModelRepository talkReadModelRepository,
    IConferenceReadModelRepository conferenceReadModelRepository
) : IGetConferenceProgramCalendarQueryHandler
{
    public async Task<Result<string>> Handle(GetConferenceProgramCalendarQuery query)
    {
        var conferenceId = new ConferenceId(new GuidV7(query.ConferenceId));
        var conferenceResult = await conferenceReadModelRepository.GetById(conferenceId);
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        if (conference.Status != nameof(ConferenceStatus.ProgramPublished))
        {
            // There is no calendar before the program is public — indistinguishable from "missing".
            return Error.NotFound($"Conference with id {conference.Id} not found.");
        }

        var talks = await talkReadModelRepository.GetByConferenceId(conferenceId);
        var talkTypeNames = conference.TalkTypes.ToDictionary(t => t.Id, t => t.Name);

        var events = ProgramTalks
            .From(talks)
            .OrderBy(t => t.SlotStart)
            .ThenBy(t => t.RoomName)
            .Select(t => new CalendarEvent(
                $"{t.Id}@{conference.Id}",
                t.SlotStart!.Value,
                t.SlotEnd!.Value,
                t.Title,
                t.RoomName,
                Describe(t, talkTypeNames.GetValueOrDefault(t.TalkTypeId, string.Empty)),
                t.Tags
            ));

        return ICalendarWriter.Write(conference.Name, events);
    }

    private static string Describe(ConferenceTalkReadModel talk, string talkTypeName)
    {
        var speakers = new[] { ProgramTalks.FullName(talk.SpeakerFirstName, talk.SpeakerLastName) }
            .Concat(talk.CoSpeakers.Select(c => ProgramTalks.FullName(c.FirstName, c.LastName)))
            .Where(name => name.Length > 0);

        var lines = new List<string>();
        if (talkTypeName.Length > 0)
            lines.Add(talkTypeName);
        lines.Add(string.Join(", ", speakers));
        lines.Add(string.Empty);
        lines.Add(talk.Abstract);
        return string.Join("\n", lines).Trim();
    }
}
