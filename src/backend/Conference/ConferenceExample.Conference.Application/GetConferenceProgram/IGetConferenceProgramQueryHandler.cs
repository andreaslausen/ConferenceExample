using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceProgram;

public interface IGetConferenceProgramQueryHandler
{
    Task<Result<IReadOnlyList<GetConferenceProgramDto>>> Handle(GetConferenceProgramQuery query);
}
