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
        // Validate conference exists
        var conferenceId = new ConferenceId(new GuidV7(query.ConferenceId));
        var conferenceResult = await conferenceReadModelRepository.GetById(conferenceId);
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var talks = await talkReadModelRepository.GetByConferenceId(conferenceId);

        return talks
            .Where(t => t.SlotStart.HasValue && t.SlotEnd.HasValue)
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
