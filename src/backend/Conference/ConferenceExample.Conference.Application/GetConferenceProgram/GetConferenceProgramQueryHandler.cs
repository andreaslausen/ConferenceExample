using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceProgram;

public class GetConferenceProgramQueryHandler(
    IConferenceTalkReadModelRepository talkReadModelRepository,
    IConferenceRepository conferenceRepository
) : IGetConferenceProgramQueryHandler
{
    public async Task<IReadOnlyList<GetConferenceProgramDto>> Handle(
        GetConferenceProgramQuery query
    )
    {
        // Validate conference exists
        var conferenceId = new ConferenceId(new GuidV7(query.ConferenceId));
        if (await conferenceRepository.GetById(conferenceId) is null)
        {
            throw new NotFoundException("Conference not found.");
        }

        var talks = await talkReadModelRepository.GetByConferenceId(conferenceId);

        return talks
            .Where(t => t.SlotStart.HasValue && t.SlotEnd.HasValue)
            .Select(t => new GetConferenceProgramDto(
                t.Id,
                t.Title,
                $"{t.SpeakerFirstName} {t.SpeakerLastName}".Trim(),
                t.SlotStart,
                t.SlotEnd,
                t.RoomId,
                t.RoomName
            ))
            .ToList();
    }
}
