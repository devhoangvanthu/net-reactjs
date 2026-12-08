using FaceRecognition.Api.Data;
using FaceRecognition.Api.Repositories;
using FaceRecognition.Api.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseInMemoryDatabase(builder.Configuration["Database:Name"] ?? "FaceRecognitionProfiles"));
builder.Services.AddScoped<UserRepository>();
builder.Services.AddSingleton<Engine>();
builder.Services.AddScoped<IFaceRegconization, FaceRegconization>();
builder.Services.AddSingleton<PhotoFrameService>();
builder.Services.AddSingleton<IFaceBoxDetector, FaceSmileDetector>();
builder.Services.AddSingleton<ISmileAnimationService, SmileAnimationService>();
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 12 * 1024 * 1024);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration["FrontendOrigin"] ?? "http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();
app.UseCors();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
app.Run();
