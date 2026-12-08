using OpenCvSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace FaceRecognition.Api.Services;

public interface IFaceBoxDetector
{
    Task<IReadOnlyList<Rectangle>> DetectFaceBoxesAsync(
        Image<Rgba32> image,
        CancellationToken cancellationToken = default);
}

public sealed class FaceSmileDetector(Engine engine) : IFaceBoxDetector
{
    public async Task<IReadOnlyList<Rectangle>> DetectFaceBoxesAsync(
        Image<Rgba32> image,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        cancellationToken.ThrowIfCancellationRequested();

        if (image.Width <= 0 || image.Height <= 0)
            return Array.Empty<Rectangle>();

        await using var ms = new MemoryStream();
        await image.SaveAsPngAsync(ms, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        using Mat cvImage = Cv2.ImDecode(ms.ToArray(), ImreadModes.Color);
        if (cvImage.Empty())
            return Array.Empty<Rectangle>();

        return engine.DetectFaceBoxes(cvImage);
    }
}