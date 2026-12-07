using OpenCvSharp;

namespace FaceRecognition.Api;

/// <summary>Local, in-memory face detection and matching using OpenCV YuNet and SFace models.</summary>
public sealed class FaceRecognitionService : IDisposable
{
    private const double MatchThreshold = 0.363;
    private readonly FaceDetectorYN detector;
    private readonly FaceRecognizerSF recognizer;

    public FaceRecognitionService(IWebHostEnvironment environment, IConfiguration configuration)
    {
        var modelDirectory = configuration["FaceModels:Directory"] ?? Path.Combine(environment.ContentRootPath, "models");
        var detectorPath = Path.Combine(modelDirectory, configuration["FaceModels:Detector"] ?? "face_detection_yunet_2023mar.onnx");
        var recognizerPath = Path.Combine(modelDirectory, configuration["FaceModels:Recognizer"] ?? "face_recognition_sface_2021dec.onnx");
        if (!File.Exists(detectorPath) || !File.Exists(recognizerPath))
            throw new FileNotFoundException($"Face models are missing. Add YuNet and SFace ONNX files to '{modelDirectory}'. See README for download instructions.");

        detector = FaceDetectorYN.Create(detectorPath, "", new Size(320, 320), 0.8f, 0.3f, 5000);
        recognizer = FaceRecognizerSF.Create(recognizerPath, "");
    }

    public async Task<object> AnalyzeProfileAsync(IFormFile photo, string username, CancellationToken ct)
    {
        using var image = await ReadImageAsync(photo, ct);
        var faces = Detect(image);
        if (faces.Count == 0) throw new InvalidDataException("No face was detected in the profile photo.");
        if (faces.Count > 1) throw new InvalidDataException("Use a profile photo with exactly one clearly visible face.");
        return new { username, faceDetected = true, faceCount = 1, imageWidth = image.Width, imageHeight = image.Height };
    }

    public async Task<object> LocateUserAsync(IFormFile profilePhoto, IFormFile groupPhoto, string username, CancellationToken ct)
    {
        using var referenceImage = await ReadImageAsync(profilePhoto, ct);
        using var groupImage = await ReadImageAsync(groupPhoto, ct);
        var referenceFaces = Detect(referenceImage);
        if (referenceFaces.Count == 0) throw new InvalidDataException("No face was detected in the profile photo.");
        if (referenceFaces.Count > 1) throw new InvalidDataException("The profile photo must contain exactly one face.");

        using var referenceFeature = GetFeature(referenceImage, referenceFaces[0]);
        var candidates = Detect(groupImage);
        var matches = new List<(Rect Bounds, double Score)>();
        foreach (var candidate in candidates)
        {
            using var feature = GetFeature(groupImage, candidate);
            var score = recognizer.Match(referenceFeature, feature, FaceRecognizerSF.DisType.Cosine);
            if (score >= MatchThreshold)
            {
                var x = Math.Max(0, (int)candidate.At<float>(0, 0));
                var y = Math.Max(0, (int)candidate.At<float>(0, 1));
                var width = Math.Min((int)candidate.At<float>(0, 2), groupImage.Width - x);
                var height = Math.Min((int)candidate.At<float>(0, 3), groupImage.Height - y);
                matches.Add((new Rect(x, y, width, height), score));
            }
        }

        foreach (var (bounds, _) in matches)
            Cv2.Rectangle(groupImage, bounds, new Scalar(0, 0, 255), 4);
        Cv2.PutText(groupImage, matches.Count > 0 ? username : "No match found", new Point(16, 36), HersheyFonts.HersheySimplex, 0.9, new Scalar(0, 0, 255), 2);
        Cv2.ImEncode(".png", groupImage, out var output);
        return new
        {
            username,
            found = matches.Count > 0,
            matchCount = matches.Count,
            matches = matches.Select(m => new { x = m.Bounds.X, y = m.Bounds.Y, width = m.Bounds.Width, height = m.Bounds.Height, similarity = Math.Round(m.Score, 3) }),
            annotatedImage = Convert.ToBase64String(output)
        };
    }

    private List<Mat> Detect(Mat image)
    {
        detector.SetInputSize(new Size(image.Width, image.Height));
        using var rows = new Mat();
        detector.Detect(image, rows);
        var result = new List<Mat>();
        for (var i = 0; i < rows.Rows; i++) result.Add(rows.Row(i).Clone());
        return result;
    }

    private Mat GetFeature(Mat image, Mat face)
    {
        using var aligned = new Mat();
        recognizer.AlignCrop(image, face, aligned);
        var feature = new Mat();
        recognizer.Feature(aligned, feature);
        return feature;
    }

    private static async Task<Mat> ReadImageAsync(IFormFile file, CancellationToken ct)
    {
        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream, ct);
        var image = Cv2.ImDecode(stream.ToArray(), ImreadModes.Color);
        if (image.Empty())
        {
            image.Dispose();
            throw new InvalidDataException("The uploaded file is not a supported image. Use JPEG, PNG, or WebP.");
        }
        return image;
    }

    public void Dispose()
    {
        detector.Dispose();
        recognizer.Dispose();
    }
}
