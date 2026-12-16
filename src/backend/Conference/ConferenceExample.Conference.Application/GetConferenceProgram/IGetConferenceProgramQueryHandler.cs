using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceProgram;

public interface IGetConferenceProgramQueryHandler
    : IHandler<GetConferenceProgramQuery, Result<IReadOnlyList<GetConferenceProgramDto>>>;
