using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.SpeakerManagement;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;

namespace ConferenceExample.Speaker.Application.GetSpeakerById;

public class GetSpeakerByIdQueryHandler(ISpeakerReadModelRepository speakerReadModelRepository)
    : IGetSpeakerByIdQueryHandler
{
    public async Task<Result<GetSpeakerByIdDto>> Handle(GetSpeakerByIdQuery query)
    {
        var speakerResult = await speakerReadModelRepository.GetById(
            new SpeakerId(new GuidV7(query.SpeakerId))
        );
        if (speakerResult.IsFailure)
        {
            return speakerResult.Error;
        }

        var speaker = speakerResult.Value;

        return new GetSpeakerByIdDto(
            speaker.Id,
            speaker.FirstName,
            speaker.LastName,
            speaker.Biography,
            speaker.Company,
            speaker.Website,
            speaker.Links ?? []
        );
    }
}
