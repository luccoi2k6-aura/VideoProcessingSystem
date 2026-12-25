
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Media.Data.Context;

/// <summary>
/// Creates a MediaDbContext instance for EF Core design-time operations.
/// </summary>
public sealed class MediaDbContextFactory
    : IDesignTimeDbContextFactory<MediaDbContext>
{
    /// <summary>
    /// Creates the database context used by EF Core tools.
    /// </summary>
    public MediaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "ConnectionStrings__MediaDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The ConnectionStrings__MediaDatabase " +
                "environment variable is not configured.");
        }

        var optionsBuilder =
            new DbContextOptionsBuilder<MediaDbContext>();

        optionsBuilder.UseNpgsql(connectionString);

        return new MediaDbContext(optionsBuilder.Options);
    }
}
