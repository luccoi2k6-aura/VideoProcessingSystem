
using Media.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Media.Data;

/// <summary>
/// Provides dependency injection extensions for the data layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the data layer services and configures
    /// the PostgreSQL database provider.
    /// </summary>
    /// <param name="services">
    /// The service collection used to register dependencies.
    /// </param>
    /// <param name="connectionString">
    /// The PostgreSQL database connection string.
    /// </param>
    /// <returns>
    /// The service collection for further configuration.
    /// </returns>
    public static IServiceCollection AddMediaData(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<MediaDbContext>(
            options =>
            {
                options.UseNpgsql(connectionString);
            },
            contextLifetime: ServiceLifetime.Scoped,
            optionsLifetime: ServiceLifetime.Scoped);

        return services;
    }
}
