using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceProgram;

public class GetConferenceProgramQueryHandler(
    IConferenceTalkReadModelRepository talkReadModelRepository,
    IConferenceReadModelRepository conferenceReadModelRepository
) : IGetConferenceProgramQueryHandler
{
    public async Task<Result<IReadOnlyList<GetConferenceProgramDto>>> Handle(
        GetConferenceProgramQuery query
    )
    {
        var conferenceId = new ConferenceId(new GuidV7(query.ConferenceId));
        var conferenceResult = await conferenceReadModelRepository.GetById(conferenceId);
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        if (conference.Status == nameof(ConferenceStatus.Draft))
        {
            // A draft is not public at all — indistinguishable from "missing" (like the conference details).
            return Error.NotFound($"Conference with id {conference.Id} not found.");
        }

        if (conference.Status != nameof(ConferenceStatus.ProgramPublished))
        {
            // Until the organizer publishes the program, nothing of the planning is public.
            return new List<GetConferenceProgramDto>();
        }

        var talks = await talkReadModelRepository.GetByConferenceId(conferenceId);

        return talks
            .Where(t =>
                t.Status == nameof(TalkStatus.Accepted)
                && t.SlotStart.HasValue
                && t.SlotEnd.HasValue
            )
            .Select(t => new GetConferenceProgramDto(
                t.Id,
                t.Title,
                $"{t.SpeakerFirstName} {t.SpeakerLastName}".Trim(),
                t.CoSpeakers.Select(c => $"{c.FirstName} {c.LastName}".Trim()).ToList(),
                t.SlotStart,
                t.SlotEnd,
                t.RoomId,
                t.RoomName
            ))
            .ToList();
    }
}
