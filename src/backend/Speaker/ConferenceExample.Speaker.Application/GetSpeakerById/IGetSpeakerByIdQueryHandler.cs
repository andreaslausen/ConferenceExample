using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.GetSpeakerById;

public interface IGetSpeakerByIdQueryHandler
{
    Task<Result<GetSpeakerByIdDto>> Handle(GetSpeakerByIdQuery query);
}
