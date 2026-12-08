using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace FaceRecognition.Api.Utilities;

public static class PhotoFilters
{
    /// <summary>
    /// Applies a pre-loaded frame template image onto a photo.
    /// 'fitMode' supports "stretch" (default) or "cover".
    /// </summary>
    public static Image<Rgba32> ApplyFrame(
        Image<Rgba32> source,
        Image<Rgba32> frameTemplate,
        string fitMode = "stretch")
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(frameTemplate);

        var result = source.Clone();
        var resizeMode = string.Equals(fitMode, "cover", StringComparison.OrdinalIgnoreCase)
            ? ResizeMode.Crop
            : ResizeMode.Stretch;

        using Image<Rgba32> resizedFrame = frameTemplate.Clone(ctx =>
            ctx.Resize(new ResizeOptions
            {
                Size = new Size(result.Width, result.Height),
                Mode = resizeMode
            }));

        result.Mutate(ctx => ctx.DrawImage(resizedFrame, 1f));
        return result;
    }

    public static Image<Rgba32> ApplyFilter(Image<Rgba32> source, string? filter, float intensity = 1.0f)
    {
        return filter?.Trim().ToLowerInvariant() switch
        {
            "beautiskin" or "beauty" or "skin" => ApplyBeautiskinFilter(source, intensity),
            "warm" => ApplyWarmFilter(source, intensity),
            "cold" or "cool" => ApplyColdFilter(source, intensity),
            "none" or "" or null => source.Clone(),
            _ => throw new ArgumentException($"Unsupported filter '{filter}'. Allowed values: none, beautiskin, warm, cold.")
        };
    }

    public static Image<Rgba32> ApplyWarmFilter(Image<Rgba32> source, float intensity = 1.0f)
    {
        intensity = Math.Clamp(intensity, 0f, 2f);
        var result = source.Clone();

        result.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                Span<Rgba32> row = accessor.GetRowSpan(y);
                for (int x = 0; x < row.Length; x++)
                {
                    ref Rgba32 p = ref row[x];

                    float r = p.R / 255f;
                    float g = p.G / 255f;
                    float b = p.B / 255f;

                    // Shift toward warm amber/golden tones
                    r = r + 0.09f * intensity;
                    g = g + 0.035f * intensity;
                    b = b - 0.08f * intensity;

                    // Gentle contrast around 0.5
                    float contrast = 1f + 0.05f * intensity;
                    r = (r - 0.5f) * contrast + 0.5f;
                    g = (g - 0.5f) * contrast + 0.5f;
                    b = (b - 0.5f) * contrast + 0.5f;

                    p.R = ToByte(r);
                    p.G = ToByte(g);
                    p.B = ToByte(b);
                }
            }
        });

        return result;
    }

    public static Image<Rgba32> ApplyColdFilter(Image<Rgba32> source, float intensity = 1.0f)
    {
        intensity = Math.Clamp(intensity, 0f, 2f);
        var result = source.Clone();

        result.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                Span<Rgba32> row = accessor.GetRowSpan(y);
                for (int x = 0; x < row.Length; x++)
                {
                    ref Rgba32 p = ref row[x];

                    float r = p.R / 255f;
                    float g = p.G / 255f;
                    float b = p.B / 255f;

                    // Shift toward cool blue/cyan tones
                    r = r - 0.075f * intensity;
                    g = g + 0.01f * intensity;
                    b = b + 0.10f * intensity;

                    // Subtle crisp contrast
                    float contrast = 1f + 0.04f * intensity;
                    r = (r - 0.5f) * contrast + 0.5f;
                    g = (g - 0.5f) * contrast + 0.5f;
                    b = (b - 0.5f) * contrast + 0.5f;

                    p.R = ToByte(r);
                    p.G = ToByte(g);
                    p.B = ToByte(b);
                }
            }
        });

        return result;
    }

    /// <summary>
    /// Smooths skin imperfections while preserving edges (eyes, hair, outlines)
    /// using an edge-aware skin-mask blend + subtle brightness/glow boost.
    /// </summary>
    public static Image<Rgba32> ApplyBeautiskinFilter(Image<Rgba32> source, float intensity = 1.0f)
    {
        intensity = Math.Clamp(intensity, 0f, 1.5f);

        // Create a smoothed pass for texture reduction
        using Image<Rgba32> smoothed = source.Clone(ctx => ctx.GaussianBlur(sigma: 3.5f));
        var result = source.Clone();

        result.ProcessPixelRows(smoothed, (origAccessor, smoothAccessor) =>
        {
            for (int y = 0; y < origAccessor.Height; y++)
            {
                Span<Rgba32> origRow = origAccessor.GetRowSpan(y);
                Span<Rgba32> smoothRow = smoothAccessor.GetRowSpan(y);

                for (int x = 0; x < origRow.Length; x++)
                {
                    ref Rgba32 orig = ref origRow[x];
                    Rgba32 smooth = smoothRow[x];

                    float r = orig.R / 255f;
                    float g = orig.G / 255f;
                    float b = orig.B / 255f;

                    float sr = smooth.R / 255f;
                    float sg = smooth.G / 255f;
                    float sb = smooth.B / 255f;

                    // Compute skin-tone weight + edge protection (do not blur sharp edges)
                    float skinMask = ComputeSkinMask(r, g, b);
                    float colorDiff = MathF.Abs(r - sr) + MathF.Abs(g - sg) + MathF.Abs(b - sb);
                    float edgeFactor = 1f - Math.Clamp(colorDiff * 4.5f, 0f, 1f);

                    float blend = Math.Clamp(skinMask * edgeFactor * intensity * 0.85f, 0f, 0.85f);

                    float outR = Lerp(r, sr, blend);
                    float outG = Lerp(g, sg, blend);
                    float outB = Lerp(b, sb, blend);

                    // Subtle brightening & soft rosy/warm glow on skin areas
                    float lift = 0.03f * intensity * skinMask;
                    outR += lift + 0.015f * intensity * skinMask;
                    outG += lift + 0.005f * intensity * skinMask;
                    outB += lift - 0.005f * intensity * skinMask;

                    orig.R = ToByte(outR);
                    orig.G = ToByte(outG);
                    orig.B = ToByte(outB);
                }
            }
        });

        return result;
    }

    private static float ComputeSkinMask(float r, float g, float b)
    {
        // Broad RGB heuristic for typical skin tones
        if (r < 0.20f || g < 0.10f || b < 0.05f) return 0f;
        if (r <= g || r <= b) return 0f;
        if ((r - g) < 0.04f) return 0f;

        float max = MathF.Max(r, MathF.Max(g, b));
        float min = MathF.Min(r, MathF.Min(g, b));
        if ((max - min) < 0.05f) return 0f;

        // Smooth falloff so transitions are natural
        float warmth = Math.Clamp((r - g) * 5f, 0f, 1f);
        float rbBalance = Math.Clamp((r - b) * 3f, 0f, 1f);
        return warmth * rbBalance;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static byte ToByte(float value) => (byte)(Math.Clamp(value, 0f, 1f) * 255f);
}