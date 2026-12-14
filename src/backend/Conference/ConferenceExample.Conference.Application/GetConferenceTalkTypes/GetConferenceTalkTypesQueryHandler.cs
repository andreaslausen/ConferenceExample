using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Application.GetConferenceTalkTypes;

public class GetConferenceTalkTypesQueryHandler(
    IConferenceReadModelRepository conferenceReadModelRepository
) : IGetConferenceTalkTypesQueryHandler
{
    public async Task<Result<IReadOnlyList<GetConferenceTalkTypesDto>>> Handle(
        GetConferenceTalkTypesQuery query
    )
    {
        var conferenceResult = await conferenceReadModelRepository.GetById(
            new ConferenceId(new GuidV7(query.ConferenceId))
        );
        if (conferenceResult.IsFailure)
        {
            return conferenceResult.Error;
        }

        return conferenceResult
            .Value.TalkTypes.Select(tt => new GetConferenceTalkTypesDto(
                tt.Id,
                tt.Name,
                tt.DurationInMinutes
            ))
            .ToList();
    }
}
