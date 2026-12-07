using FaceRecognition.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FaceRecognition.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.HasIndex(profile => profile.Username).IsUnique();
            entity.Property(profile => profile.Username).HasMaxLength(100).IsRequired();
            entity.Property(profile => profile.Photo).IsRequired();
        });
    }
}
