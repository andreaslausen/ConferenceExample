using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceTalkTypes;

public class GetConferenceTalkTypesQueryHandler(IConferenceRepository conferenceRepository)
    : IGetConferenceTalkTypesQueryHandler
{
    public async Task<Result<IReadOnlyList<GetConferenceTalkTypesDto>>> Handle(
        GetConferenceTalkTypesQuery query
    )
    {
        var conferenceResult = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(query.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        var conference = conferenceResult.Value;

        return conference
            .TalkTypes.Select(tt => new GetConferenceTalkTypesDto(
                tt.Id.Value.Value,
                tt.Name.Value,
                tt.DurationInMinutes
            ))
            .ToList();
    }
}
