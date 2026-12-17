using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationDeclined;

public interface ICoSpeakerInvitationDeclinedEventHandler : IHandler<StoredEvent>;
