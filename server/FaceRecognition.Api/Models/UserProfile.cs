namespace FaceRecognition.Api.Models;

public sealed class UserProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public byte[] Photo { get; set; } = [];
    public bool FaceDetected { get; set; }
    public int FaceCount { get; set; }
    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
