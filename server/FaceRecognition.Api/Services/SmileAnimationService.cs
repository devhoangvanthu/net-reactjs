using FaceRecognition.Api.Utilities;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace FaceRecognition.Api.Services;

public sealed record SmileAnimationOptions(
    string? Filter = null,
    float FilterIntensity = 1.0f,
    string? FrameName = null,
    string FrameFitMode = "stretch",
    int FrameCount = 14,
    int FrameDelayMs = 75,
    float SmileStrength = 0.9f,
    IReadOnlyList<Rectangle>? FaceBoxes = null
);

public sealed record SmileAnimationResult(
    byte[] Content,
    string ContentType,
    string FileName
);

public interface ISmileAnimationService
{
    Task<SmileAnimationResult> AnimateSmileAsync(
        Image<Rgba32> sourceImage,
        SmileAnimationOptions options,
        CancellationToken cancellationToken = default);
}

public sealed class SmileAnimationService(
    PhotoFrameService photoFrameService,
    IFaceBoxDetector faceBoxDetector) : ISmileAnimationService
{
    public async Task<SmileAnimationResult> AnimateSmileAsync(
        Image<Rgba32> sourceImage,
        SmileAnimationOptions options,
        CancellationToken cancellationToken = default)
    {
        int frames = Math.Clamp(options.FrameCount, 4, 30);
        int delayMs = Math.Clamp(options.FrameDelayMs, 30, 500);
        float strength = Math.Clamp(options.SmileStrength, 0.1f, 1.0f);

        // 1. Detect faces first on the oriented source image
        IReadOnlyList<Rectangle> detectedBoxes = options.FaceBoxes is { Count: > 0 }
            ? options.FaceBoxes
            : await faceBoxDetector.DetectFaceBoxesAsync(sourceImage, cancellationToken);

        // 2. Apply filter/frame to build the base image
        using Image<Rgba32> basePhoto = await ApplyFilterAndOptionalFrameAsync(
            sourceImage,
            options.Filter,
            options.FilterIntensity,
            options.FrameName,
            options.FrameFitMode,
            cancellationToken);

        // If no faces were detected, return a non-warped animated GIF of basePhoto
        if (detectedBoxes.Count == 0)
        {
            using var staticGif = new Image<Rgba32>(basePhoto.Width, basePhoto.Height);
            basePhoto.ProcessPixelRows(staticGif, (src, dst) =>
            {
                for (int y = 0; y < src.Height; y++)
                    src.GetRowSpan(y).CopyTo(dst.GetRowSpan(y));
            });

            var staticMeta = staticGif.Frames.RootFrame.Metadata.GetGifMetadata();
            staticMeta.FrameDelay = delayMs / 10;
            staticMeta.DisposalMode = FrameDisposalMode.RestoreToBackground;

            using var staticMs = new MemoryStream();
            await staticGif.SaveAsGifAsync(staticMs, new GifEncoder
            {
                ColorTableMode = FrameColorTableMode.Global
            }, cancellationToken);

            return new SmileAnimationResult(
                Content: staticMs.ToArray(),
                ContentType: "image/gif",
                FileName: "smile_animation.gif"
            );
        }

        const int maxWidth = 720;
        double scale = 1.0;
        if (basePhoto.Width > maxWidth)
        {
            scale = maxWidth / (double)basePhoto.Width;
            int targetHeight = Math.Max(1, (int)Math.Round(basePhoto.Height * scale));
            basePhoto.Mutate(ctx => ctx.Resize(maxWidth, targetHeight));
        }

        // 3. Scale detected face boxes to working animation coordinates
        var targetFaces = new List<RectangleF>(detectedBoxes.Count);
        foreach (var box in detectedBoxes)
        {
            float x = (float)(box.X * scale);
            float y = (float)(box.Y * scale);
            float w = (float)(box.Width * scale);
            float h = (float)(box.Height * scale);
            if (w > 8 && h > 8)
                targetFaces.Add(new RectangleF(x, y, w, h));
        }

        // 4. Animate each detected face across the GIF frames
        using var animated = new Image<Rgba32>(basePhoto.Width, basePhoto.Height);
        animated.Metadata.GetGifMetadata().RepeatCount = 0;

        for (int i = 0; i < frames; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            double t = frames == 1 ? 1.0 : i / (double)(frames - 1);
            double wave = Math.Pow(Math.Sin(t * Math.PI), 0.85) * strength;

            using Image<Rgba32> frame = RenderSmileFrame(basePhoto, targetFaces, wave);
            var frameMeta = frame.Frames.RootFrame.Metadata.GetGifMetadata();
            frameMeta.FrameDelay = delayMs / 10;
            frameMeta.DisposalMode = FrameDisposalMode.RestoreToBackground;

            if (i == 0)
            {
                frame.ProcessPixelRows(animated, (srcAccessor, dstAccessor) =>
                {
                    for (int y = 0; y < srcAccessor.Height; y++)
                        srcAccessor.GetRowSpan(y).CopyTo(dstAccessor.GetRowSpan(y));
                });
                var rootMeta = animated.Frames.RootFrame.Metadata.GetGifMetadata();
                rootMeta.FrameDelay = delayMs / 10;
                rootMeta.DisposalMode = FrameDisposalMode.RestoreToBackground;
            }
            else
            {
                animated.Frames.AddFrame(frame.Frames.RootFrame);
            }
        }

        using var ms = new MemoryStream();
        await animated.SaveAsGifAsync(ms, new GifEncoder
        {
            ColorTableMode = FrameColorTableMode.Global
        }, cancellationToken);

        return new SmileAnimationResult(
            Content: ms.ToArray(),
            ContentType: "image/gif",
            FileName: "smile_animation.gif"
        );
    }

    private static Image<Rgba32> RenderSmileFrame(
        Image<Rgba32> source,
        IReadOnlyList<RectangleF> faces,
        double wave)
    {
        if (wave <= 0.001 || faces.Count == 0)
            return source.Clone();

        int w = source.Width;
        int h = source.Height;
        var output = new Image<Rgba32>(w, h);

        var warps = new SmileWarpRegion[faces.Count];
        for (int f = 0; f < faces.Count; f++)
        {
            RectangleF face = faces[f];

            float mouthCenterX = face.X + (face.Width * 0.50f);
            float mouthCenterY = face.Y + (face.Height * 0.70f);
            float radiusX = Math.Max(14f, face.Width * 0.34f);
            float radiusY = Math.Max(12f, face.Height * 0.24f);
            float maxLiftPx = Math.Max(3f, face.Height * 0.065f) * (float)wave;

            warps[f] = new SmileWarpRegion(
                CenterX: mouthCenterX,
                CenterY: mouthCenterY,
                RadiusX: radiusX,
                RadiusY: radiusY,
                MaxLiftPx: maxLiftPx,
                Wave: (float)wave
            );
        }

        source.ProcessPixelRows(output, (srcAccessor, dstAccessor) =>
        {
            for (int y = 0; y < h; y++)
            {
                Span<Rgba32> dstRow = dstAccessor.GetRowSpan(y);

                for (int x = 0; x < w; x++)
                {
                    float sampleX = x;
                    float sampleY = y;
                    float totalLiftFactor = 0f;

                    for (int f = 0; f < warps.Length; f++)
                    {
                        SmileWarpRegion rw = warps[f];
                        float dx = (x - rw.CenterX) / rw.RadiusX;
                        float dy = (y - rw.CenterY) / rw.RadiusY;
                        float distSq = (dx * dx) + (dy * dy);

                        if (distSq < 1f)
                        {
                            float falloff = 1f - distSq;
                            falloff *= falloff;

                            float cornerBoost = 0.65f + (0.35f * Math.Min(1f, Math.Abs(dx) * 1.4f));
                            float lift = rw.MaxLiftPx * falloff * cornerBoost;

                            sampleY += lift;
                            sampleX -= dx * (rw.MaxLiftPx * 0.14f) * falloff;
                            totalLiftFactor = Math.Max(totalLiftFactor, falloff * rw.Wave);
                        }
                    }

                    Rgba32 sampled = SampleBilinear(srcAccessor, w, h, sampleX, sampleY);

                    if (totalLiftFactor > 0.001f)
                    {
                        sampled.R = ClampToByte(sampled.R * (1f + (0.06f * totalLiftFactor)));
                        sampled.G = ClampToByte(sampled.G * (1f + (0.045f * totalLiftFactor)));
                        sampled.B = ClampToByte(sampled.B * (1f + (0.02f * totalLiftFactor)));
                    }

                    dstRow[x] = sampled;
                }
            }
        });

        return output;
    }

    private static Rgba32 SampleBilinear(
        PixelAccessor<Rgba32> accessor,
        int width,
        int height,
        float x,
        float y)
    {
        float clampedX = Math.Clamp(x, 0f, width - 1f);
        float clampedY = Math.Clamp(y, 0f, height - 1f);

        int x0 = (int)Math.Floor(clampedX);
        int y0 = (int)Math.Floor(clampedY);
        int x1 = Math.Min(x0 + 1, width - 1);
        int y1 = Math.Min(y0 + 1, height - 1);

        float tx = clampedX - x0;
        float ty = clampedY - y0;

        Rgba32 p00 = accessor.GetRowSpan(y0)[x0];
        Rgba32 p10 = accessor.GetRowSpan(y0)[x1];
        Rgba32 p01 = accessor.GetRowSpan(y1)[x0];
        Rgba32 p11 = accessor.GetRowSpan(y1)[x1];

        float r = Lerp(Lerp(p00.R, p10.R, tx), Lerp(p01.R, p11.R, tx), ty);
        float g = Lerp(Lerp(p00.G, p10.G, tx), Lerp(p01.G, p11.G, tx), ty);
        float b = Lerp(Lerp(p00.B, p10.B, tx), Lerp(p01.B, p11.B, tx), ty);
        float a = Lerp(Lerp(p00.A, p10.A, tx), Lerp(p01.A, p11.A, tx), ty);

        return new Rgba32(
            ClampToByte(r),
            ClampToByte(g),
            ClampToByte(b),
            ClampToByte(a));
    }

    private static float Lerp(float a, float b, float t) => a + ((b - a) * t);

    private static byte ClampToByte(float value) =>
        (byte)Math.Clamp((int)Math.Round(value), 0, 255);

    private async Task<Image<Rgba32>> ApplyFilterAndOptionalFrameAsync(
        Image<Rgba32> source,
        string? filterName,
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
            ? PhotoFilters.ApplyFilter(source, filterName!, intensity)
            : source.Clone();

        if (!hasFrame)
            return current;

        using var previous = current;
        using Image<Rgba32> frameTemplate = await photoFrameService.LoadFrameAsync(frameName!, cancellationToken);
        return PhotoFilters.ApplyFrame(previous, frameTemplate, frameFitMode);
    }

    private readonly record struct SmileWarpRegion(
        float CenterX,
        float CenterY,
        float RadiusX,
        float RadiusY,
        float MaxLiftPx,
        float Wave
    );
}