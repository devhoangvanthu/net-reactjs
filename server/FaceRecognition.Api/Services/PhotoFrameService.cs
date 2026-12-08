using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace FaceRecognition.Api.Services;

public sealed record FrameInfo(
    string Name,
    string FileName,
    int Width,
    int Height,
    long SizeBytes,
    DateTimeOffset UpdatedAt
);

public sealed record CreateFrameOptions(
    string Name,
    int Width = 1200,
    int Height = 1200,
    int BorderThickness = 64,
    int BottomExtraPadding = 0,
    int InnerCornerRadius = 0,
    string OuterColorHex = "#FFFFFF",
    string InnerAccentHex = "#D4AF37",
    int AccentThickness = 4
);

public sealed class PhotoFrameService
{
    public string FramesDirectory { get; }

    public PhotoFrameService(IWebHostEnvironment env)
    {
        // Stores frames at <ProjectRoot>/frames
        FramesDirectory = System.IO.Path.Combine(env.ContentRootPath, "frames");
        Directory.CreateDirectory(FramesDirectory);
    }

    public async Task<FrameInfo> CreateFrameAsync(CreateFrameOptions options, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(options.Name))
            throw new ArgumentException("Frame name is required.", nameof(options));

        int width = Math.Clamp(options.Width, 128, 4096);
        int height = Math.Clamp(options.Height, 128, 4096);
        int border = Math.Clamp(options.BorderThickness, 8, Math.Min(width, height) / 3);
        int bottomExtra = Math.Clamp(options.BottomExtraPadding, 0, height / 3);
        int radius = Math.Clamp(options.InnerCornerRadius, 0, Math.Min(width, height) / 6);
        int accentWidth = Math.Clamp(options.AccentThickness, 0, 24);

        Color outerColor = Color.ParseHex(NormalizeHex(options.OuterColorHex, "#FFFFFF"));
        Color accentColor = Color.ParseHex(NormalizeHex(options.InnerAccentHex, "#D4AF37"));

        string safeSlug = SanitizeFrameName(options.Name);
        string fileName = $"{safeSlug}.png";
        string fullPath = System.IO.Path.Combine(FramesDirectory, fileName);

        int cutoutLeft = border;
        int cutoutTop = border;
        int cutoutRight = width - border;
        int cutoutBottom = height - border - bottomExtra;
        int cutoutWidth = Math.Max(32, cutoutRight - cutoutLeft);
        int cutoutHeight = Math.Max(32, cutoutBottom - cutoutTop);

        using var frame = new Image<Rgba32>(width, height);
        Rgba32 outerRgba = outerColor.ToPixel<Rgba32>();
        Rgba32 accentRgba = accentColor.ToPixel<Rgba32>();
        float r = radius;

        frame.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                Span<Rgba32> row = accessor.GetRowSpan(y);
                for (int x = 0; x < row.Length; x++)
                {
                    float sdf = RoundedBoxSdf(
                        x + 0.5f,
                        y + 0.5f,
                        cutoutLeft,
                        cutoutTop,
                        cutoutRight,
                        cutoutBottom,
                        r);

                    if (sdf < 0f)
                    {
                        row[x] = new Rgba32(0, 0, 0, 0);
                    }
                    else if (accentWidth > 0 && sdf <= accentWidth)
                    {
                        row[x] = accentRgba;
                    }
                    else
                    {
                        row[x] = outerRgba;
                    }
                }
            }
        });

        static float RoundedBoxSdf(
            float px,
            float py,
            float left,
            float top,
            float right,
            float bottom,
            float radius)
        {
            float cx = (left + right) * 0.5f;
            float cy = (top + bottom) * 0.5f;
            float halfW = MathF.Max(0f, (right - left) * 0.5f - radius);
            float halfH = MathF.Max(0f, (bottom - top) * 0.5f - radius);

            float dx = MathF.Abs(px - cx) - halfW;
            float dy = MathF.Abs(py - cy) - halfH;

            float outsideDist = MathF.Sqrt(MathF.Max(dx, 0f) * MathF.Max(dx, 0f) + MathF.Max(dy, 0f) * MathF.Max(dy, 0f));
            float insideDist = MathF.Min(MathF.Max(dx, dy), 0f);

            return outsideDist + insideDist - radius;
        }

        await frame.SaveAsPngAsync(fullPath, ct);

        var fileInfo = new FileInfo(fullPath);
        return new FrameInfo(
            Name: safeSlug,
            FileName: fileName,
            Width: frame.Width,
            Height: frame.Height,
            SizeBytes: fileInfo.Length,
            UpdatedAt: fileInfo.LastWriteTimeUtc
        );
    }

    public async Task<IReadOnlyList<FrameInfo>> ListFramesAsync(CancellationToken ct = default)
    {
        Directory.CreateDirectory(FramesDirectory);
        var results = new List<FrameInfo>();

        foreach (string file in Directory.GetFiles(FramesDirectory, "*.png").OrderBy(p => p))
        {
            var info = new FileInfo(file);
            var ident = await Image.IdentifyAsync(file, ct);
            results.Add(new FrameInfo(
                Name: System.IO.Path.GetFileNameWithoutExtension(info.Name),
                FileName: info.Name,
                Width: ident?.Width ?? 0,
                Height: ident?.Height ?? 0,
                SizeBytes: info.Length,
                UpdatedAt: info.LastWriteTimeUtc
            ));
        }

        return results;
    }

    public string ResolveFramePath(string frameName)
    {
        string safeSlug = SanitizeFrameName(frameName);
        string fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(FramesDirectory, $"{safeSlug}.png"));
        string rootFullPath = System.IO.Path.GetFullPath(FramesDirectory);

        if (!fullPath.StartsWith(rootFullPath + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid frame name.");

        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Frame '{safeSlug}' was not found in '{FramesDirectory}'.");

        return fullPath;
    }

    public async Task<Image<Rgba32>> LoadFrameAsync(string frameName, CancellationToken ct = default)
    {
        string path = ResolveFramePath(frameName);
        return await Image.LoadAsync<Rgba32>(path, ct);
    }

    public static string SanitizeFrameName(string? frameName)
    {
        if (string.IsNullOrWhiteSpace(frameName))
            throw new ArgumentException("Frame name is required.", nameof(frameName));

        string normalized = frameName.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);

        foreach (char c in normalized)
        {
            if (c == 'đ')
            {
                sb.Append('d');
                continue;
            }

            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        string ascii = sb.ToString().Normalize(NormalizationForm.FormC);
        string slug = Regex.Replace(ascii, @"[^a-z0-9-_]+", "-").Trim('-');

        if (string.IsNullOrWhiteSpace(slug))
            throw new ArgumentException("Frame name must contain letters or numbers.", nameof(frameName));

        return slug;
    }

    private static string NormalizeHex(string? hex, string fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return fallback;

        string trimmed = hex.Trim();
        return trimmed.StartsWith('#') ? trimmed : $"#{trimmed}";
    }
}