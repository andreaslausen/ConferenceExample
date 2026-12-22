using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.AcceptCoSpeakerInvitation;

public interface IAcceptCoSpeakerInvitationCommandHandler
    : IHandler<AcceptCoSpeakerInvitationCommand, Result>;
