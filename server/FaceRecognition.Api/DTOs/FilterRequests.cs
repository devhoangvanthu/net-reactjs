using Microsoft.AspNetCore.Mvc;

namespace FaceRecognition.Api.DTOs;

public sealed class FilterPhotoRequest
{
    [FromForm(Name = "photo")]
    public IFormFile? Photo { get; set; }

    [FromForm(Name = "filter")]
    public string? Filter { get; set; }

    [FromForm(Name = "intensity")]
    public float Intensity { get; set; } = 1.0f;
}

// If RecognizeProfileRequest and LocateUserRequest are partial classes, you can extend them:
public partial class RecognizeProfileRequest
{
    [FromForm(Name = "filter")]
    public string? Filter { get; set; }

    [FromForm(Name = "filterIntensity")]
    public float FilterIntensity { get; set; } = 1.0f;
}

public partial class LocateUserRequest
{
    [FromForm(Name = "filter")]
    public string? Filter { get; set; }

    [FromForm(Name = "filterIntensity")]
    public float FilterIntensity { get; set; } = 1.0f;
}