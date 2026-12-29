
using Media.Data.Context;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Media.Api.HealthChecks;

/// <summary>
/// Checks whether the application can connect
/// to the PostgreSQL database.
/// </summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<DatabaseHealthCheck> _logger;

    public DatabaseHealthCheck(
        IServiceScopeFactory scopeFactory,
        ILogger<DatabaseHealthCheck> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<MediaDbContext>();

            bool canConnect = await dbContext.Database
                .CanConnectAsync(cancellationToken);

            if (canConnect)
            {
                return HealthCheckResult.Healthy(
                    "Database connection is available.");
            }

            _logger.LogWarning(
                "Database health check failed.");

            return HealthCheckResult.Unhealthy(
                "Database connection is unavailable.");
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "An error occurred during database health check.");

            return HealthCheckResult.Unhealthy(
                "Database health check failed.");
        }
    }
}
