using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetCoSpeakerInvitations;

public interface IGetCoSpeakerInvitationsQueryHandler
    : IHandler<GetCoSpeakerInvitationsQuery, Result<IReadOnlyList<GetCoSpeakerInvitationsDto>>>;
