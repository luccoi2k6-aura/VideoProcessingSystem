using Media.Shared.Entities;
using Media.Shared.Enums;

Console.WriteLine("========================================");
Console.WriteLine("   MEDIA.SHARED - SMOKE TESTS");
Console.WriteLine("========================================");

int passed = 0;
int failed = 0;

// Test 1: JobStatus enum.
Check(
    "JobStatus contains 5 states",
    Enum.GetNames<JobStatus>().SequenceEqual(
        new[] { "Pending", "Queued", "Processing",
                "Completed", "Failed" }));

// Test 2: TaskType enum.
Check(
    "TaskType contains 3 task types",
    Enum.GetNames<TaskType>().SequenceEqual(
        new[] { "Thumbnail", "Metadata", "Transcode" }));

// Create a sample video.
var video = new Video
{
    OriginalFileName = "sample.mp4",
    FilePath = "uploads/sample.mp4",
    ContentType = "video/mp4",
    FileSize = 10485760
};

// Test 3: Video identifier.
Check(
    "Video ID is generated automatically",
    video.Id != Guid.Empty);

// Test 4: Video information.
Check(
    "Video information is correct",
    video.OriginalFileName == "sample.mp4"
    && video.FilePath == "uploads/sample.mp4"
    && video.ContentType == "video/mp4"
    && video.FileSize == 10485760);

// Test 5: Video creation time.
Check(
    "Video CreatedAt uses UTC",
    video.CreatedAt.Kind == DateTimeKind.Utc);

// Test 6: Initial navigation collection.
Check(
    "Video initially contains no jobs",
    video.Jobs.Count == 0);

// Create three jobs for the same video.
var thumbnailJob = new Job
{
    VideoId = video.Id,
    Video = video,
    TaskType = TaskType.Thumbnail
};

var metadataJob = new Job
{
    VideoId = video.Id,
    Video = video,
    TaskType = TaskType.Metadata
};

var transcodeJob = new Job
{
    VideoId = video.Id,
    Video = video,
    TaskType = TaskType.Transcode,
    Parameters = "{\"resolution\":\"720p\"}"
};

Job[] jobs =
[
    thumbnailJob,
    metadataJob,
    transcodeJob
];

// Test 7: Job identifiers.
Check(
    "Job IDs are unique and not empty",
    jobs.All(job => job.Id != Guid.Empty)
    && jobs.Select(job => job.Id).Distinct().Count() == 3);

// Test 8: Default job status.
Check(
    "Default JobStatus is Pending",
    jobs.All(job => job.Status == JobStatus.Pending));

// Test 9: Default progress.
Check(
    "Default Progress is 0",
    jobs.All(job => job.Progress == 0));

// Test 10: Default retry count.
Check(
    "Default RetryCount is 0",
    jobs.All(job => job.RetryCount == 0));

// Test 11: Nullable properties.
Check(
    "Unprocessed jobs have no results or lease",
    jobs.All(job =>
        job.ResultPath is null
        && job.ResultData is null
        && job.ErrorMessage is null
        && job.StartedAt is null
        && job.CompletedAt is null
        && job.ProcessingToken is null
        && job.LeaseExpiresAt is null));

// Test 12: Job timestamps.
Check(
    "Job timestamps use UTC",
    jobs.All(job =>
        job.CreatedAt.Kind == DateTimeKind.Utc
        && job.UpdatedAt.Kind == DateTimeKind.Utc));

// Add jobs to the video.
foreach (var job in jobs)
{
    video.Jobs.Add(job);
}

// Test 13: Foreign key.
Check(
    "All jobs reference the same VideoId",
    jobs.All(job => job.VideoId == video.Id));

// Test 14: One-to-many relationship.
Check(
    "Video contains exactly 3 jobs",
    video.Jobs.Count == 3
    && jobs.All(job => video.Jobs.Contains(job)));

// Test 15: Navigation property.
Check(
    "Job navigation points to the correct video",
    jobs.All(job => ReferenceEquals(job.Video, video)));

// Test 16: Task parameters.
Check(
    "Transcode parameters are stored correctly",
    transcodeJob.Parameters == "{\"resolution\":\"720p\"}");

// Print video and job information.
Console.WriteLine();
Console.WriteLine("VIDEO INFORMATION");
Console.WriteLine($"Video ID: {video.Id}");
Console.WriteLine($"File name: {video.OriginalFileName}");
Console.WriteLine($"File size: {video.FileSize} bytes");
Console.WriteLine($"Total jobs: {video.Jobs.Count}");

Console.WriteLine();
Console.WriteLine("JOB INFORMATION");

foreach (var job in video.Jobs)
{
    Console.WriteLine(
        $"{job.TaskType} | {job.Status} | " +
        $"Progress: {job.Progress}%");
}

// Print test summary.
Console.WriteLine();
Console.WriteLine("========================================");
Console.WriteLine($"Total tests: {passed + failed}");
Console.WriteLine($"Passed: {passed}");
Console.WriteLine($"Failed: {failed}");
Console.WriteLine("========================================");

if (failed == 0)
{
    Console.WriteLine("ALL TESTS PASSED!");
}
else
{
    Console.WriteLine("SOME TESTS FAILED!");
}

return failed == 0 ? 0 : 1;

// Helper method for checking test conditions.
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
