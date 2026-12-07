using FaceRecognition.Api.DTOs;
using FaceRecognition.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FaceRecognition.Api.Controllers;

[ApiController]
[Route("api/users")]
public sealed class FaceRegconizationController(IFaceRegconization faceRegconization) : ControllerBase
{
    private const long MaxPhotoSize = 10 * 1024 * 1024;

    [HttpPost("recognize")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<FaceProfileResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FaceProfileResultDto>> Recognize([FromForm] RecognizeProfileRequest request, CancellationToken cancellationToken)
    {
        if (request.Photo is null || request.Photo.Length == 0)
            return BadRequest(new { error = "photo is required." });
        if (request.Photo.Length > MaxPhotoSize)
            return BadRequest(new { error = "Photo must be 10 MB or smaller." });

        try
        {
            return Ok(await faceRegconization.RecognizeProfileAsync(request, cancellationToken));
        }
        catch (InvalidDataException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpPost("locate")]
    [RequestSizeLimit(22 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<FaceLocateResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FaceLocateResultDto>> Locate([FromForm] LocateUserRequest request, CancellationToken cancellationToken)
    {
        if (request.ProfilePhoto is null || request.ProfilePhoto.Length == 0)
            return BadRequest(new { error = "profilePhoto is required." });
        if (request.GroupPhoto is null || request.GroupPhoto.Length == 0)
            return BadRequest(new { error = "groupPhoto is required." });
        if (request.ProfilePhoto.Length > MaxPhotoSize || request.GroupPhoto.Length > MaxPhotoSize)
            return BadRequest(new { error = "Each photo must be 10 MB or smaller." });

        try
        {
            return Ok(await faceRegconization.LocateUserAsync(request, cancellationToken));
        }
        catch (InvalidDataException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }
}
