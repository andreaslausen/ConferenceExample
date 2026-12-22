using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.InviteCoSpeaker;

public interface IInviteCoSpeakerCommandHandler : IHandler<InviteCoSpeakerCommand, Result>;
