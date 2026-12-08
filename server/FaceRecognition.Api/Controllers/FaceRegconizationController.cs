using FaceRecognition.Api.DTOs;
using FaceRecognition.Api.Services;
using FaceRecognition.Api.Utilities;
using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace FaceRecognition.Api.Controllers;

[ApiController]
[Route("api/users")]
public sealed class FaceRegconizationController(IFaceRegconization faceRegconization, PhotoFrameService photoFrameService, ISmileAnimationService smileAnimationService) : ControllerBase
{
    private const long MaxPhotoSize = 10 * 1024 * 1024;

    [HttpPost("recognize")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<FaceProfileResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FaceProfileResultDto>> Recognize(
        [FromForm] RecognizeProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Photo is null || request.Photo.Length == 0)
            return BadRequest(new { error = "photo is required." });
        if (request.Photo.Length > MaxPhotoSize)
            return BadRequest(new { error = "Photo must be 10 MB or smaller." });

        try
        {
            await using var filtered = await CreateFilteredFormFileAsync(
                request.Photo,
                request.Filter,
                request.FilterIntensity,
                cancellationToken);

            if (filtered is not null)
                request.Photo = filtered.File;

            return Ok(await faceRegconization.RecognizeProfileAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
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
    public async Task<ActionResult<FaceLocateResultDto>> Locate(
        [FromForm] LocateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ProfilePhoto is null || request.ProfilePhoto.Length == 0)
            return BadRequest(new { error = "profilePhoto is required." });
        if (request.GroupPhoto is null || request.GroupPhoto.Length == 0)
            return BadRequest(new { error = "groupPhoto is required." });
        if (request.ProfilePhoto.Length > MaxPhotoSize || request.GroupPhoto.Length > MaxPhotoSize)
            return BadRequest(new { error = "Each photo must be 10 MB or smaller." });

        try
        {
            await using var filteredProfile = await CreateFilteredFormFileAsync(
                request.ProfilePhoto,
                request.Filter,
                request.FilterIntensity,
                cancellationToken);

            await using var filteredGroup = await CreateFilteredFormFileAsync(
                request.GroupPhoto,
                request.Filter,
                request.FilterIntensity,
                cancellationToken);

            if (filteredProfile is not null)
                request.ProfilePhoto = filteredProfile.File;

            if (filteredGroup is not null)
                request.GroupPhoto = filteredGroup.File;

            return Ok(await faceRegconization.LocateUserAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (InvalidDataException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    // POST api/users/filters/beautiskin | warm | cold
    [HttpPost("filters/{filterName}")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ApplyNamedFilter(
        string filterName,
        [FromForm] IFormFile? photo,
        [FromForm] float intensity = 1.0f,
        CancellationToken cancellationToken = default)
    {
        return await ProcessFilterResponseAsync(photo, filterName, intensity, cancellationToken);
    }

    // POST api/users/filters/apply
    [HttpPost("filters/apply")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ApplyFilter(
        [FromForm] FilterPhotoRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ProcessFilterResponseAsync(
            request.Photo,
            request.Filter ?? "none",
            request.Intensity,
            cancellationToken);
    }

    private async Task<IActionResult> ProcessFilterResponseAsync(
        IFormFile? photo,
        string filterName,
        float intensity,
        CancellationToken cancellationToken)
    {
        if (photo is null || photo.Length == 0)
            return BadRequest(new { error = "photo is required." });
        if (photo.Length > MaxPhotoSize)
            return BadRequest(new { error = "Photo must be 10 MB or smaller." });

        try
        {
            await using var inputStream = photo.OpenReadStream();
            using Image<Rgba32> loaded = await Image.LoadAsync<Rgba32>(inputStream, cancellationToken);
            loaded.Mutate(ctx => ctx.AutoOrient());

            using Image<Rgba32> filtered = PhotoFilters.ApplyFilter(loaded, filterName, intensity);

            var outputStream = new MemoryStream();
            await filtered.SaveAsync(outputStream, new JpegEncoder { Quality = 90 }, cancellationToken);
            outputStream.Position = 0;

            string safeName = PhotoFrameService.SanitizeFrameName(filterName.Trim().ToLowerInvariant());
            return File(outputStream, "image/jpeg", $"filtered_{safeName}.jpg");
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (UnknownImageFormatException)
        {
            return BadRequest(new { error = "Unsupported or corrupted image format." });
        }
    }// GET api/users/frames
    [HttpGet("frames")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListFrames(CancellationToken cancellationToken = default)
    {
        var frames = await photoFrameService.ListFramesAsync(cancellationToken);
        return Ok(new
        {
            directory = photoFrameService.FramesDirectory,
            count = frames.Count,
            frames
        });
    }

    // POST api/users/frames
    [HttpPost("frames")]
    [ProducesResponseType<FrameInfo>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateFrame(
        [FromBody] CreateFrameOptions options,
        CancellationToken cancellationToken = default)
    {
        try
        {
            FrameInfo created = await photoFrameService.CreateFrameAsync(options, cancellationToken);
            return Created($"/api/users/frames/{Uri.EscapeDataString(created.Name)}", created);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    // POST api/users/frames/{frameName}/apply
    [HttpPost("frames/{frameName}/apply")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ApplyFrameToPhoto(
        string frameName,
        [FromForm] IFormFile? photo,
        [FromForm] string fitMode = "stretch",
        [FromForm] string? filter = null,
        [FromForm] float filterIntensity = 1.0f,
        CancellationToken cancellationToken = default)
    {
        if (photo is null || photo.Length == 0)
            return BadRequest(new { error = "photo is required." });
        if (photo.Length > MaxPhotoSize)
            return BadRequest(new { error = "Photo must be 10 MB or smaller." });

        try
        {
            await using var inputStream = photo.OpenReadStream();
            using Image<Rgba32> loaded = await Image.LoadAsync<Rgba32>(inputStream, cancellationToken);
            loaded.Mutate(ctx => ctx.AutoOrient());

            using Image<Rgba32> filtered = await ApplyFilterAndOptionalFrameAsync(
                loaded,
                filter ?? "none",
                filterIntensity,
                frameName,
                fitMode,
                cancellationToken);

            var outputStream = new MemoryStream();
            await filtered.SaveAsync(outputStream, new JpegEncoder { Quality = 92 }, cancellationToken);
            outputStream.Position = 0;

            string safeFrameName = PhotoFrameService.SanitizeFrameName(frameName);
            return File(outputStream, "image/jpeg", $"framed_{safeFrameName}.jpg");
        }
        catch (FileNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (UnknownImageFormatException)
        {
            return BadRequest(new { error = "Unsupported or corrupted image format." });
        }
    }

    // POST api/users/animate-smile
    [HttpPost("animate-smile")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AnimateSmile(
        [FromForm] IFormFile? photo,
        [FromForm] string? filter = null,
        [FromForm] float filterIntensity = 1.0f,
        [FromForm] string? frameName = null,
        [FromForm] string frameFitMode = "stretch",
        [FromForm] float smileStrength = 0.85f,
        [FromForm] int frameCount = 12,
        [FromForm] int frameDelayMs = 80,
        [FromForm] bool openMouth = true,
        [FromForm] bool showTeeth = true,
        CancellationToken cancellationToken = default)
    {
        if (photo is null || photo.Length == 0)
            return BadRequest(new { error = "photo is required." });
        if (photo.Length > MaxPhotoSize)
            return BadRequest(new { error = "Photo must be 10 MB or smaller." });

        try
        {
            await using var inputStream = photo.OpenReadStream();
            using Image<Rgba32> loaded = await Image.LoadAsync<Rgba32>(inputStream, cancellationToken);
            loaded.Mutate(ctx => ctx.AutoOrient());

            var options = new SmileAnimationOptions(
                Filter: filter,
                FilterIntensity: filterIntensity,
                FrameName: frameName,
                FrameFitMode: frameFitMode,
                FrameCount: frameCount,
                FrameDelayMs: frameDelayMs,
                SmileStrength: smileStrength,
                OpenMouth: openMouth,
                ShowTeeth: showTeeth
            );

            SmileAnimationResult result = await smileAnimationService.AnimateSmileAsync(
                loaded,
                options,
                cancellationToken);

            return File(result.Content, result.ContentType, result.FileName);
        }
        catch (FileNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (UnknownImageFormatException)
        {
            return BadRequest(new { error = "Unsupported or corrupted image format." });
        }
    }

    private async Task<Image<Rgba32>> ApplyFilterAndOptionalFrameAsync(
    Image<Rgba32> source,
    string filterName,
    float intensity,
    string? frameName,
    string frameFitMode,
    CancellationToken cancellationToken)
    {
        bool hasFilter = !string.IsNullOrWhiteSpace(filterName) &&
            !string.Equals(filterName.Trim(), "none", StringComparison.OrdinalIgnoreCase);
        bool hasFrame = !string.IsNullOrWhiteSpace(frameName) &&
            !string.Equals(frameName.Trim(), "none", StringComparison.OrdinalIgnoreCase);

        Image<Rgba32> current = hasFilter
            ? PhotoFilters.ApplyFilter(source, filterName, intensity)
            : source.Clone();

        if (!hasFrame)
            return current;

        using var previous = current;
        using Image<Rgba32> frameTemplate = await photoFrameService.LoadFrameAsync(frameName!, cancellationToken);
        return PhotoFilters.ApplyFrame(previous, frameTemplate, frameFitMode);
    }

    private static async Task<FilteredFormFile?> CreateFilteredFormFileAsync(
        IFormFile sourceFile,
        string? filterName,
        float intensity,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filterName) ||
            string.Equals(filterName.Trim(), "none", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        await using var inputStream = sourceFile.OpenReadStream();
        using Image<Rgba32> loaded = await Image.LoadAsync<Rgba32>(inputStream, cancellationToken);
        loaded.Mutate(ctx => ctx.AutoOrient());

        using Image<Rgba32> filtered = PhotoFilters.ApplyFilter(loaded, filterName, intensity);

        var memoryStream = new MemoryStream();
        await filtered.SaveAsync(memoryStream, new JpegEncoder { Quality = 92 }, cancellationToken);
        memoryStream.Position = 0;

        string baseName = Path.GetFileNameWithoutExtension(sourceFile.FileName);
        return new FilteredFormFile(memoryStream, sourceFile.Name, $"{baseName}_filtered.jpg", sourceFile.Headers);
    }
}