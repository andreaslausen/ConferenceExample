using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceTalkTypes;

public interface IGetConferenceTalkTypesQueryHandler
{
    Task<Result<IReadOnlyList<GetConferenceTalkTypesDto>>> Handle(
        GetConferenceTalkTypesQuery query
    );
}
