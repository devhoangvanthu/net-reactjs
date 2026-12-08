namespace FaceRecognition.Api.Services;

public sealed class FilteredFormFile(MemoryStream stream, string name, string fileName, IHeaderDictionary? headers) : IAsyncDisposable
{
    public IFormFile File { get; } = new FormFile(stream, 0, stream.Length, name, fileName)
    {
        Headers = headers ?? new HeaderDictionary(),
        ContentType = "image/jpeg"
    };

    public ValueTask DisposeAsync() => stream.DisposeAsync();
}