using ConferenceExample.Speaker.Application.CreateSpeakerProfile;
using ConferenceExample.Speaker.Application.GetMyProfile;
using ConferenceExample.Speaker.Application.GetSpeakerById;
using ConferenceExample.Speaker.Application.SearchSpeakers;
using ConferenceExample.Speaker.Application.UpdateSpeakerProfile;
using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.ValueObjects;

namespace ConferenceExample.Speaker.Application;

public class SpeakerService(
    ICreateSpeakerProfileCommandHandler createSpeakerProfileCommandHandler,
    IUpdateSpeakerProfileCommandHandler updateSpeakerProfileCommandHandler,
    IGetMyProfileQueryHandler getMyProfileQueryHandler,
    IGetSpeakerByIdQueryHandler getSpeakerByIdQueryHandler,
    ISearchSpeakersQueryHandler searchSpeakersQueryHandler
) : ISpeakerService
{
    public async Task<SpeakerProfileCreatedDto> CreateProfile(CreateSpeakerProfileDto dto)
    {
        var command = new CreateSpeakerProfileCommand(
            dto.FirstName,
            dto.LastName,
            dto.Biography,
            dto.Company,
            dto.Website,
            dto.Links
        );
        return await createSpeakerProfileCommandHandler.Handle(command);
    }

    public async Task<Result> UpdateProfile(UpdateSpeakerProfileDto dto)
    {
        var command = new UpdateSpeakerProfileCommand(
            dto.FirstName,
            dto.LastName,
            dto.Biography,
            dto.Company,
            dto.Website,
            dto.Links
        );
        return await updateSpeakerProfileCommandHandler.Handle(command);
    }

    public async Task<Result<GetMyProfileDto>> GetMyProfile()
    {
        return await getMyProfileQueryHandler.Handle(new GetMyProfileQuery());
    }

    public async Task<Result<GetSpeakerByIdDto>> GetSpeakerById(Guid speakerId)
    {
        return await getSpeakerByIdQueryHandler.Handle(new GetSpeakerByIdQuery(speakerId));
    }

    public async Task<
        Result<(IReadOnlyList<SearchSpeakersDto> Items, int TotalCount)>
    > SearchSpeakers(string query, int page, int pageSize)
    {
        return await searchSpeakersQueryHandler.Handle(
            new SearchSpeakersQuery(new SearchTerm(query), new PageRequest(page, pageSize))
        );
    }
}
