using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.GetSpeakerById;

public interface IGetSpeakerByIdQueryHandler
    : IHandler<GetSpeakerByIdQuery, Result<GetSpeakerByIdDto>>;
