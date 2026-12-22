using ConferenceExample.API.Extensions;
using ConferenceExample.Authentication;
using ConferenceExample.Speaker.Application;
using ConferenceExample.Speaker.Application.CreateSpeakerProfile;
using ConferenceExample.Speaker.Application.GetMyProfile;
using ConferenceExample.Speaker.Application.GetSpeakerById;
using ConferenceExample.Speaker.Application.SearchSpeakers;
using ConferenceExample.Speaker.Application.UpdateSpeakerProfile;
using ConferenceExample.Speaker.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Speakers")]
public class SpeakersController(ISpeakerService speakerService) : ControllerBase
{
    [HttpGet(Name = "SearchSpeakers")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<PagedResult<SearchSpeakersDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<SearchSpeakersDto>>> SearchSpeakers(
        [FromQuery] string query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20
    )
    {
        return (await speakerService.SearchSpeakers(query, page, pageSize)).Match(speakers =>
            Ok(
                new PagedResult<SearchSpeakersDto>(
                    speakers.Items,
                    speakers.TotalCount,
                    page,
                    pageSize
                )
            )
        );
    }

    [HttpPost("profile", Name = "CreateSpeakerProfile")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<SpeakerProfileCreatedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateProfile([FromBody] CreateSpeakerProfileDto dto)
    {
        var result = await speakerService.CreateProfile(dto);
        return Created($"/api/speakers/{result.SpeakerId}", result);
    }

    [HttpPut("profile", Name = "UpdateSpeakerProfile")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateSpeakerProfileDto dto)
    {
        return (await speakerService.UpdateProfile(dto)).Match(NoContent);
    }

    [HttpGet("profile", Name = "GetMyProfile")]
    [Authorize(Roles = nameof(UserRole.Speaker))]
    [ProducesResponseType<GetMyProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GetMyProfileDto>> GetMyProfile()
    {
        var result = await speakerService.GetMyProfile();

        // The caller's own profile is a resource every speaker starts without: "no profile yet" is
        // a regular state, not a missing resource. 204 keeps the browser console free of errors.
        if (result.IsFailure && result.Error.Type == ErrorType.NotFound)
        {
            return NoContent();
        }

        return result.Match(profile => Ok(profile));
    }

    [HttpGet("{id:guid}", Name = "GetSpeakerById")]
    [Authorize]
    [ProducesResponseType<GetSpeakerByIdDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetSpeakerByIdDto>> GetSpeakerById(Guid id)
    {
        return (await speakerService.GetSpeakerById(id)).Match(speaker => Ok(speaker));
    }
}
