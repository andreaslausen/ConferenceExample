using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceTalkTypes;

public class GetConferenceTalkTypesQueryHandler(IConferenceRepository conferenceRepository)
    : IGetConferenceTalkTypesQueryHandler
{
    public async Task<IReadOnlyList<GetConferenceTalkTypesDto>> Handle(
        GetConferenceTalkTypesQuery query
    )
    {
        var conference = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(query.ConferenceId))
        ) ?? throw new NotFoundException("Conference not found.");

        return conference
            .TalkTypes.Select(tt => new GetConferenceTalkTypesDto(
                tt.Id.Value.Value,
                tt.Name.Value,
                tt.DurationInMinutes
            ))
            .ToList();
    }
}
