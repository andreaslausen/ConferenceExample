using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceTalkTypes;

public interface IGetConferenceTalkTypesQueryHandler
    : IHandler<GetConferenceTalkTypesQuery, Result<IReadOnlyList<GetConferenceTalkTypesDto>>>;
