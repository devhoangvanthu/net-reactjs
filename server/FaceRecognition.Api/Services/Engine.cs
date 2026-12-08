using FaceRecognition.Api.DTOs;
using OpenCvSharp;

namespace FaceRecognition.Api.Services;

/// <summary>
/// Face detection and matching using OpenCV YuNet and SFace.
/// The lock protects the native detector and recognizer because this service is a singleton.
/// </summary>
public sealed class Engine : IDisposable
{
    private const double MatchThreshold = 0.363;

    private readonly object syncRoot = new();
    private readonly FaceDetectorYN detector;
    private readonly FaceRecognizerSF recognizer;

    public Engine(IWebHostEnvironment environment, IConfiguration configuration)
    {
        var modelDirectory = configuration["FaceModels:Directory"]
            ?? Path.Combine(environment.ContentRootPath, "Models");

        var detectorPath = Path.Combine(
            modelDirectory,
            configuration["FaceModels:Detector"] ?? "face_detection_yunet_2023mar.onnx");

        var recognizerPath = Path.Combine(
            modelDirectory,
            configuration["FaceModels:Recognizer"] ?? "face_recognition_sface_2021dec.onnx");

        if (!File.Exists(detectorPath) || !File.Exists(recognizerPath))
        {
            throw new FileNotFoundException(
                $"Face models are missing. Add the YuNet and SFace ONNX files to '{modelDirectory}'.");
        }

        detector = FaceDetectorYN.Create(
            detectorPath,
            string.Empty,
            new Size(320, 320),
            scoreThreshold: 0.8f,
            nmsThreshold: 0.3f,
            topK: 5000);

        recognizer = FaceRecognizerSF.Create(recognizerPath, string.Empty);
    }

    public IReadOnlyList<SixLabors.ImageSharp.Rectangle> DetectFaceBoxes(Mat image)
    {
        if (image is null || image.Empty())
            return Array.Empty<SixLabors.ImageSharp.Rectangle>();

        lock (syncRoot)
        {
            var faces = Detect(image);
            try
            {
                var boxes = new List<SixLabors.ImageSharp.Rectangle>(faces.Count);

                foreach (var face in faces)
                {
                    int x = Math.Clamp((int)Math.Round(face.At<float>(0, 0)), 0, Math.Max(0, image.Width - 1));
                    int y = Math.Clamp((int)Math.Round(face.At<float>(0, 1)), 0, Math.Max(0, image.Height - 1));
                    int width = Math.Clamp((int)Math.Round(face.At<float>(0, 2)), 0, image.Width - x);
                    int height = Math.Clamp((int)Math.Round(face.At<float>(0, 3)), 0, image.Height - y);

                    if (width > 0 && height > 0)
                        boxes.Add(new SixLabors.ImageSharp.Rectangle(x, y, width, height));
                }

                return boxes;
            }
            finally
            {
                DisposeFaces(faces);
            }
        }
    }

    public async Task<FaceProfileResultDto> RecognizeProfileAsync(
        IFormFile photo,
        string username,
        CancellationToken cancellationToken)
    {
        using var image = await ReadImageAsync(photo, cancellationToken);

        lock (syncRoot)
        {
            var faces = Detect(image);

            try
            {
                if (faces.Count == 0)
                    throw new InvalidDataException("No face was detected in the profile photo.");

                if (faces.Count > 1)
                    throw new InvalidDataException("Use a profile photo with exactly one clearly visible face.");

                return new FaceProfileResultDto(
                    username,
                    FaceDetected: true,
                    FaceCount: 1,
                    ImageWidth: image.Width,
                    ImageHeight: image.Height);
            }
            finally
            {
                DisposeFaces(faces);
            }
        }
    }

    public async Task<FaceLocateResultDto> LocateUserAsync(
        IFormFile profilePhoto,
        IFormFile groupPhoto,
        string username,
        CancellationToken cancellationToken)
    {
        using var referenceImage = await ReadImageAsync(profilePhoto, cancellationToken);
        using var groupImage = await ReadImageAsync(groupPhoto, cancellationToken);

        lock (syncRoot)
        {
            var referenceFaces = Detect(referenceImage);
            var candidates = new List<Mat>();

            try
            {
                if (referenceFaces.Count == 0)
                    throw new InvalidDataException("No face was detected in the profile photo.");

                if (referenceFaces.Count > 1)
                    throw new InvalidDataException("The profile photo must contain exactly one face.");

                using var referenceFeature = GetFeature(referenceImage, referenceFaces[0]);
                candidates = Detect(groupImage);

                var matches = new List<FaceMatchDto>();

                foreach (var candidate in candidates)
                {
                    using var feature = GetFeature(groupImage, candidate);

                    // The enum is FaceRecognizerSFDisType, not FaceRecognizerSF.DisType.
                    var score = recognizer.Match(
                        referenceFeature,
                        feature,
                        FaceRecognizerSFDisType.Cosine);

                    if (score < MatchThreshold)
                        continue;

                    var x = Math.Clamp((int)candidate.At<float>(0, 0), 0, groupImage.Width - 1);
                    var y = Math.Clamp((int)candidate.At<float>(0, 1), 0, groupImage.Height - 1);
                    var width = Math.Clamp((int)candidate.At<float>(0, 2), 1, groupImage.Width - x);
                    var height = Math.Clamp((int)candidate.At<float>(0, 3), 1, groupImage.Height - y);

                    matches.Add(new FaceMatchDto(x, y, width, height, Math.Round(score, 3)));
                }

                foreach (var match in matches)
                {
                    Cv2.Rectangle(
                        groupImage,
                        new Rect(match.X, match.Y, match.Width, match.Height),
                        new Scalar(0, 0, 255),
                        thickness: 4);
                }

                Cv2.PutText(
                    groupImage,
                    matches.Count > 0 ? username : "No match found",
                    new Point(16, 36),
                    HersheyFonts.HersheySimplex,
                    0.9,
                    new Scalar(0, 0, 255),
                    thickness: 2);

                Cv2.ImEncode(".png", groupImage, out var output);

                return new FaceLocateResultDto(
                    username,
                    matches.Count > 0,
                    matches.Count,
                    matches,
                    Convert.ToBase64String(output));
            }
            finally
            {
                DisposeFaces(referenceFaces);
                DisposeFaces(candidates);
            }
        }
    }

    private List<Mat> Detect(Mat image)
    {
        detector.SetInputSize(new Size(image.Width, image.Height));

        using var rows = new Mat();
        detector.Detect(image, rows);

        var faces = new List<Mat>(rows.Rows);

        for (var index = 0; index < rows.Rows; index++)
            faces.Add(rows.Row(index).Clone());

        return faces;
    }

    private Mat GetFeature(Mat image, Mat face)
    {
        using var alignedFace = new Mat();
        recognizer.AlignCrop(image, face, alignedFace);

        var feature = new Mat();
        recognizer.Feature(alignedFace, feature);

        return feature;
    }

    private static async Task<Mat> ReadImageAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);

        var image = Cv2.ImDecode(stream.ToArray(), ImreadModes.Color);

        if (image.Empty())
        {
            image.Dispose();
            throw new InvalidDataException("The uploaded file is not a supported image. Use JPEG or PNG.");
        }

        return image;
    }

    private static void DisposeFaces(IEnumerable<Mat> faces)
    {
        foreach (var face in faces)
            face.Dispose();
    }

    public void Dispose()
    {
        detector.Dispose();
        recognizer.Dispose();
    }
}