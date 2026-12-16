using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.UpdateConferenceDetails;

public interface IUpdateConferenceDetailsCommandHandler
    : IHandler<UpdateConferenceDetailsCommand, Result>;
