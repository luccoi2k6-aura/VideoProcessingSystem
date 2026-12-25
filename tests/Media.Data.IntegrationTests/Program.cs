
using Media.Data.Context;
using Media.Shared.Entities;
using Media.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.Json;

Console.WriteLine("========================================");
Console.WriteLine("   MEDIA.DATA - INTEGRATION TESTS");
Console.WriteLine("========================================");

int passed = 0;
int failed = 0;

var videoId = Guid.NewGuid();
var thumbnailJobId = Guid.NewGuid();
var metadataJobId = Guid.NewGuid();
var transcodeJobId = Guid.NewGuid();

var factory = new MediaDbContextFactory();

await using var db = factory.CreateDbContext([]);

try
{
    // 01. Database connection.
    Check(
        "Database connection",
        await db.Database.CanConnectAsync());

    // 02. Database provider.
    Check(
        "PostgreSQL provider",
        db.Database.ProviderName ==
        "Npgsql.EntityFrameworkCore.PostgreSQL");

    // 03. Migration status.
    var pendingMigrations =
        await db.Database.GetPendingMigrationsAsync();

    Check(
        "No pending migrations",
        !pendingMigrations.Any());

    // Create test video.
    var video = new Video
    {
        Id = videoId,
        OriginalFileName = "integration-test.mp4",
        FilePath = $"uploads/{videoId}.mp4",
        ContentType = "video/mp4",
        FileSize = 10485760
    };

    db.Videos.Add(video);

    await db.SaveChangesAsync();

    // 04. Insert video.
    Check(
        "Insert video",
        await db.Videos.AnyAsync(v => v.Id == videoId));

    db.ChangeTracker.Clear();

    var savedVideo = await db.Videos
        .AsNoTracking()
        .SingleAsync(v => v.Id == videoId);

    // 05. Read video information.
    Check(
        "Read video information",
        savedVideo.OriginalFileName == "integration-test.mp4"
        && savedVideo.FileSize == 10485760
        && savedVideo.ContentType == "video/mp4");

    // 06. UTC timestamp.
    Check(
        "Video timestamp uses UTC",
        savedVideo.CreatedAt.Kind == DateTimeKind.Utc);

    // Create three processing jobs.
    var thumbnailJob = new Job
    {
        Id = thumbnailJobId,
        VideoId = videoId,
        TaskType = TaskType.Thumbnail,
        Parameters = "{\"timestampSeconds\":5}"
    };

    var metadataJob = new Job
    {
        Id = metadataJobId,
        VideoId = videoId,
        TaskType = TaskType.Metadata
    };

    var transcodeJob = new Job
    {
        Id = transcodeJobId,
        VideoId = videoId,
        TaskType = TaskType.Transcode,
        Parameters = "{\"resolution\":\"720p\"}"
    };

    db.Jobs.AddRange(
        thumbnailJob,
        metadataJob,
        transcodeJob);

    await db.SaveChangesAsync();

    db.ChangeTracker.Clear();

    // 07. Insert jobs.
    Check(
        "Insert three jobs",
        await db.Jobs.CountAsync(
            j => j.VideoId == videoId) == 3);

    var loadedVideo = await db.Videos
        .AsNoTracking()
        .Include(v => v.Jobs)
        .SingleAsync(v => v.Id == videoId);

    // 08. One-to-Many relationship.
    Check(
        "Video contains three jobs",
        loadedVideo.Jobs.Count == 3);

    // 09. Foreign key values.
    Check(
        "Jobs reference the correct video",
        loadedVideo.Jobs.All(j => j.VideoId == videoId));

    // 10. Enum round-trip.
    Check(
        "TaskType enum round-trip",
        loadedVideo.Jobs.Select(j => j.TaskType)
            .ToHashSet()
            .SetEquals(Enum.GetValues<TaskType>()));

    // 11. Default job status.
    Check(
        "Default job status is Pending",
        loadedVideo.Jobs.All(
            j => j.Status == JobStatus.Pending));

    // 12. Default progress.
    Check(
        "Default progress is zero",
        loadedVideo.Jobs.All(j => j.Progress == 0));

    // 13. Default retry count.
    Check(
        "Default retry count is zero",
        loadedVideo.Jobs.All(j => j.RetryCount == 0));

    var loadedTranscode = loadedVideo.Jobs
        .Single(j => j.Id == transcodeJobId);

    // 14. JSONB parameters.
    using (var json = JsonDocument.Parse(
        loadedTranscode.Parameters!))
    {
        Check(
            "JSONB parameters round-trip",
            json.RootElement
                .GetProperty("resolution")
                .GetString() == "720p");
    }

    // 15. Nullable JSONB.
    Check(
        "Nullable JSONB parameters",
        loadedVideo.Jobs
            .Single(j => j.Id == metadataJobId)
            .Parameters is null);

    // 16. Verify enum storage using raw SQL.
    var storedStatus = await db.Database
        .SqlQuery<string>(
            $"""
            SELECT "Status" AS "Value"
            FROM "Jobs"
            WHERE "Id" = {thumbnailJobId}
            """)
        .SingleAsync();

    Check(
        "Enum is stored as a string",
        storedStatus == "Pending");

    // Update metadata job.
    var metadata = await db.Jobs
        .SingleAsync(j => j.Id == metadataJobId);

    metadata.Status = JobStatus.Completed;
    metadata.Progress = 100;
    metadata.StartedAt = DateTime.UtcNow;
    metadata.CompletedAt = DateTime.UtcNow;
    metadata.UpdatedAt = DateTime.UtcNow;
    metadata.ResultData =
        "{\"width\":1920,\"height\":1080}";

    await db.SaveChangesAsync();

    db.ChangeTracker.Clear();

    var savedMetadata = await db.Jobs
        .AsNoTracking()
        .SingleAsync(j => j.Id == metadataJobId);

    // 17. Update job status.
    Check(
        "Update job status",
        savedMetadata.Status == JobStatus.Completed);

    // 18. Update progress.
    Check(
        "Update job progress",
        savedMetadata.Progress == 100);

    // 19. JSONB result data.
    using (var json = JsonDocument.Parse(
        savedMetadata.ResultData!))
    {
        Check(
            "JSONB result data round-trip",
            json.RootElement.GetProperty("width").GetInt32()
                == 1920
            && json.RootElement.GetProperty("height").GetInt32()
                == 1080);
    }

    // 20. Foreign key constraint.
    await ExpectDatabaseErrorAsync(
        "Reject invalid foreign key",
        PostgresErrorCodes.ForeignKeyViolation,
        async () =>
        {
            db.Jobs.Add(new Job
            {
                VideoId = Guid.NewGuid(),
                TaskType = TaskType.Thumbnail
            });

            await db.SaveChangesAsync();
        });

    // 21. Progress constraint.
    await ExpectDatabaseErrorAsync(
        "Reject progress greater than 100",
        PostgresErrorCodes.CheckViolation,
        async () =>
        {
            await db.Jobs
                .Where(j => j.Id == thumbnailJobId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.Progress, 101));
        });

    // 22. Retry count constraint.
    await ExpectDatabaseErrorAsync(
        "Reject negative retry count",
        PostgresErrorCodes.CheckViolation,
        async () =>
        {
            await db.Jobs
                .Where(j => j.Id == thumbnailJobId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.RetryCount, -1));
        });

    // 23. Delete restriction.
    await ExpectDatabaseErrorAsync(
        "Reject deleting video with jobs",
        PostgresErrorCodes.ForeignKeyViolation,
        async () =>
        {
            await db.Videos
                .Where(v => v.Id == videoId)
                .ExecuteDeleteAsync();
        });

    // Prepare a queued job for atomic claim.
    await db.Jobs
        .Where(j => j.Id == thumbnailJobId)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(j => j.Status, JobStatus.Queued)
            .SetProperty(j => j.UpdatedAt, DateTime.UtcNow));

    var workerAToken = Guid.NewGuid();
    var workerBToken = Guid.NewGuid();

    // 24. First worker claims the job.
    int workerAResult = await ClaimJobAsync(workerAToken);

    Check(
        "First worker claims queued job",
        workerAResult == 1);

    // 25. Second worker cannot claim the same job.
    int workerBResult = await ClaimJobAsync(workerBToken);

    Check(
        "Second worker cannot claim processing job",
        workerBResult == 0);

    var claimedJob = await db.Jobs
        .AsNoTracking()
        .SingleAsync(j => j.Id == thumbnailJobId);

    // 26. Processing token.
    Check(
        "Processing token belongs to first worker",
        claimedJob.ProcessingToken == workerAToken);

    // 27. Processing lease.
    Check(
        "Processing lease is configured",
        claimedJob.LeaseExpiresAt.HasValue
        && claimedJob.LeaseExpiresAt.Value > DateTime.UtcNow);

    // 28. Reject updates from the wrong worker.
    int invalidUpdate = await db.Jobs
        .Where(j =>
            j.Id == thumbnailJobId
            && j.Status == JobStatus.Processing
            && j.ProcessingToken == workerBToken)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(j => j.Progress, 90));

    Check(
        "Reject update with incorrect processing token",
        invalidUpdate == 0);

    // 29. Accept updates from the correct worker.
    int validUpdate = await db.Jobs
        .Where(j =>
            j.Id == thumbnailJobId
            && j.Status == JobStatus.Processing
            && j.ProcessingToken == workerAToken)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(j => j.Progress, 50)
            .SetProperty(j => j.UpdatedAt, DateTime.UtcNow));

    Check(
        "Accept update with correct processing token",
        validUpdate == 1);

    // 30. Verify persisted progress.
    var updatedJob = await db.Jobs
        .AsNoTracking()
        .SingleAsync(j => j.Id == thumbnailJobId);

    Check(
        "Atomic progress update is persisted",
        updatedJob.Progress == 50);

    // 31. Update retry count.
    await db.Jobs
        .Where(j => j.Id == transcodeJobId)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(j => j.RetryCount, j => j.RetryCount + 1)
            .SetProperty(j => j.UpdatedAt, DateTime.UtcNow));

    var retriedJob = await db.Jobs
        .AsNoTracking()
        .SingleAsync(j => j.Id == transcodeJobId);

    Check(
        "Retry count is incremented",
        retriedJob.RetryCount == 1);
}
catch (Exception ex)
{
    failed++;

    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"[ERROR] {ex.GetType().Name}");
    Console.WriteLine(ex.Message);
    Console.ResetColor();
}
finally
{
    // Remove only data created by this test run.
    try
    {
        db.ChangeTracker.Clear();

        await db.Jobs
            .Where(j => j.VideoId == videoId)
            .ExecuteDeleteAsync();

        await db.Videos
            .Where(v => v.Id == videoId)
            .ExecuteDeleteAsync();

        // 32. Verify job cleanup.
        Check(
            "Test jobs are removed",
            !await db.Jobs.AnyAsync(
                j => j.VideoId == videoId));

        // 33. Verify video cleanup.
        Check(
            "Test video is removed",
            !await db.Videos.AnyAsync(
                v => v.Id == videoId));
    }
    catch (Exception ex)
    {
        failed++;

        Console.WriteLine(
            $"[CLEANUP ERROR] {ex.Message}");

        Console.WriteLine(
            $"Test VideoId: {videoId}");
    }
}

Console.WriteLine();
Console.WriteLine("========================================");
Console.WriteLine($"Total tests: {passed + failed}");
Console.WriteLine($"Passed: {passed}");
Console.WriteLine($"Failed: {failed}");
Console.WriteLine("========================================");

Console.WriteLine(
    failed == 0
        ? "ALL INTEGRATION TESTS PASSED!"
        : "SOME INTEGRATION TESTS FAILED!");

return failed == 0 ? 0 : 1;

// Test assertion helper.
void Check(string name, bool condition)
{
    if (condition)
    {
        passed++;
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"[PASS] {name}");
    }
    else
    {
        failed++;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[FAIL] {name}");
    }

    Console.ResetColor();
}

// Verify expected PostgreSQL constraint errors.
async Task ExpectDatabaseErrorAsync(
    string name,
    string expectedSqlState,
    Func<Task> action)
{
    try
    {
        await action();

        Check(name, false);
    }
    catch (DbUpdateException ex)
        when (ex.InnerException is PostgresException pg)
    {
        Check(name, pg.SqlState == expectedSqlState);
    }
    catch (PostgresException ex)
    {
        Check(name, ex.SqlState == expectedSqlState);
    }
    finally
    {
        db.ChangeTracker.Clear();
    }
}

// Atomically claim a queued job.
async Task<int> ClaimJobAsync(Guid processingToken)
{
    await using var workerDb =
        factory.CreateDbContext([]);

    var now = DateTime.UtcNow;
    var leaseExpiresAt = now.AddSeconds(60);

    return await workerDb.Jobs
        .Where(j =>
            j.Id == thumbnailJobId
            && j.Status == JobStatus.Queued)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(j => j.Status, JobStatus.Processing)
            .SetProperty(j => j.ProcessingToken, processingToken)
            .SetProperty(j => j.LeaseExpiresAt, leaseExpiresAt)
            .SetProperty(j => j.StartedAt, now)
            .SetProperty(j => j.UpdatedAt, now));
}
