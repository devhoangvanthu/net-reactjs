using System.ComponentModel.DataAnnotations;

namespace FaceRecognition.Api.DTOs;

public partial class RecognizeProfileRequest
{
    [Required, StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public IFormFile Photo { get; set; } = null!;
}

public partial class LocateUserRequest
{
    [Required, StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public IFormFile ProfilePhoto { get; set; } = null!;

    [Required]
    public IFormFile GroupPhoto { get; set; } = null!;
}

public sealed record FaceProfileResultDto(string Username, bool FaceDetected, int FaceCount, int ImageWidth, int ImageHeight);
public sealed record FaceMatchDto(int X, int Y, int Width, int Height, double Similarity);
public sealed record FaceLocateResultDto(string Username, bool Found, int MatchCount, IReadOnlyList<FaceMatchDto> Matches, string AnnotatedImage);
