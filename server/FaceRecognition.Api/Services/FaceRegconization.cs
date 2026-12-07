using FaceRecognition.Api.DTOs;
using FaceRecognition.Api.Models;
using FaceRecognition.Api.Repositories;

namespace FaceRecognition.Api.Services;

/// <summary>Application service coordinating face processing and in-memory profile persistence.</summary>
public sealed class FaceRegconization(Engine engine, UserRepository users) : IFaceRegconization
{
    public async Task<FaceProfileResultDto> RecognizeProfileAsync(RecognizeProfileRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var result = await engine.RecognizeProfileAsync(request.Photo, username, cancellationToken);
        await users.UpdateProfileAsync(await CreateProfileAsync(username, request.Photo, result, cancellationToken), cancellationToken);
        return result;
    }

    public async Task<FaceLocateResultDto> LocateUserAsync(LocateUserRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var result = await engine.LocateUserAsync(request.ProfilePhoto, request.GroupPhoto, username, cancellationToken);
        var profile = new FaceProfileResultDto(username, true, 1, 0, 0);
        await users.UpdateProfileAsync(await CreateProfileAsync(username, request.ProfilePhoto, profile, cancellationToken), cancellationToken);
        return result;
    }

    private static async Task<UserProfile> CreateProfileAsync(string username, IFormFile photo, FaceProfileResultDto result, CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        await photo.CopyToAsync(stream, cancellationToken);
        return new UserProfile
        {
            Username = username,
            Photo = stream.ToArray(),
            FaceDetected = result.FaceDetected,
            FaceCount = result.FaceCount,
            ImageWidth = result.ImageWidth,
            ImageHeight = result.ImageHeight,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }
}
