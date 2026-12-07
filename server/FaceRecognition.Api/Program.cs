using FaceRecognition.Api;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<FaceRecognitionService>();
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 12 * 1024 * 1024);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration["FrontendOrigin"] ?? "http://localhost:5173")
        .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/users/recognize", async (IFormFile? photo, string? username, FaceRecognitionService recognition, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(username)) return Results.BadRequest(new { error = "username is required." });
    if (photo is null || photo.Length == 0) return Results.BadRequest(new { error = "photo is required." });
    if (photo.Length > 10 * 1024 * 1024) return Results.BadRequest(new { error = "Photo must be 10 MB or smaller." });

    try
    {
        var result = await recognition.AnalyzeProfileAsync(photo, username.Trim(), ct);
        return Results.Ok(result);
    }
    catch (InvalidDataException ex) { return Results.BadRequest(new { error = ex.Message }); }
    catch (FileNotFoundException ex) { return Results.Problem(ex.Message, statusCode: 503); }
});

app.MapPost("/api/users/locate", async (IFormFile? profilePhoto, IFormFile? groupPhoto, string? username, FaceRecognitionService recognition, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(username)) return Results.BadRequest(new { error = "username is required." });
    if (profilePhoto is null || profilePhoto.Length == 0) return Results.BadRequest(new { error = "profilePhoto is required." });
    if (groupPhoto is null || groupPhoto.Length == 0) return Results.BadRequest(new { error = "groupPhoto is required." });
    if (profilePhoto.Length > 10 * 1024 * 1024 || groupPhoto.Length > 10 * 1024 * 1024)
        return Results.BadRequest(new { error = "Each photo must be 10 MB or smaller." });

    try
    {
        var result = await recognition.LocateUserAsync(profilePhoto, groupPhoto, username.Trim(), ct);
        return Results.Ok(result);
    }
    catch (InvalidDataException ex) { return Results.BadRequest(new { error = ex.Message }); }
    catch (FileNotFoundException ex) { return Results.Problem(ex.Message, statusCode: 503); }
});

app.Run();
