using FaceRecognition.Api.Data;
using FaceRecognition.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FaceRecognition.Api.Repositories;

public sealed class UserRepository(ApplicationDbContext dbContext)
{
    public async Task<UserProfile> UpdateProfileAsync(UserProfile profile, CancellationToken cancellationToken)
    {
        var existing = await dbContext.UserProfiles
            .FirstOrDefaultAsync(user => user.Username == profile.Username, cancellationToken);

        if (existing is null)
        {
            dbContext.UserProfiles.Add(profile);
            existing = profile;
        }
        else
        {
            existing.Photo = profile.Photo;
            existing.FaceDetected = profile.FaceDetected;
            existing.FaceCount = profile.FaceCount;
            existing.ImageWidth = profile.ImageWidth;
            existing.ImageHeight = profile.ImageHeight;
            existing.UpdatedAtUtc = profile.UpdatedAtUtc;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return existing;
    }
}
