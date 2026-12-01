using ConferenceExample.API.Extensions;
using ConferenceExample.Authentication;
using ConferenceExample.Speaker.Application.CreateSpeakerProfile;
using ConferenceExample.Speaker.Application.GetMyProfile;
using ConferenceExample.Speaker.Application.GetSpeakerById;
using ConferenceExample.Speaker.Application.UpdateSpeakerProfile;
using ConferenceExample.Speaker.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Speakers")]
public class SpeakersController(ISpeakerService speakerService) : ControllerBase
{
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
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetMyProfileDto>> GetMyProfile()
    {
        var profile = await speakerService.GetMyProfile();

        if (profile is null)
            return NotFound();

        return Ok(profile);
    }

    [HttpGet("{id:guid}", Name = "GetSpeakerById")]
    [Authorize]
    [ProducesResponseType<GetSpeakerByIdDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetSpeakerByIdDto>> GetSpeakerById(Guid id)
    {
        var speaker = await speakerService.GetSpeakerById(id);

        if (speaker is null)
            return NotFound();

        return Ok(speaker);
    }
}
