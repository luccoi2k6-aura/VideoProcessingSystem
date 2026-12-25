
using Media.Shared.Entities;
using Microsoft.EntityFrameworkCore;

namespace Media.Data.Context;

/// <summary>
/// Represents the database context for the video processing system.
/// </summary>
public sealed class MediaDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the MediaDbContext class.
    /// </summary>
    public MediaDbContext(
        DbContextOptions<MediaDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets the collection of uploaded videos.
    /// </summary>
    public DbSet<Video> Videos => Set<Video>();

    /// <summary>
    /// Gets the collection of video processing jobs.
    /// </summary>
    public DbSet<Job> Jobs => Set<Job>();

    /// <summary>
    /// Configures the database model and entity mappings.
    /// </summary>
    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(MediaDbContext).Assembly);
    }
}
