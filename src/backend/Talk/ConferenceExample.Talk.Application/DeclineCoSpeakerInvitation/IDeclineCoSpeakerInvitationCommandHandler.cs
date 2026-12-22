using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.DeclineCoSpeakerInvitation;

public interface IDeclineCoSpeakerInvitationCommandHandler
    : IHandler<DeclineCoSpeakerInvitationCommand, Result>;
