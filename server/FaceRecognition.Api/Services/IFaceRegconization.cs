using FaceRecognition.Api.DTOs;

namespace FaceRecognition.Api.Services;

public interface IFaceRegconization
{
    Task<FaceProfileResultDto> RecognizeProfileAsync(RecognizeProfileRequest request, CancellationToken cancellationToken);
    Task<FaceLocateResultDto> LocateUserAsync(LocateUserRequest request, CancellationToken cancellationToken);
}
