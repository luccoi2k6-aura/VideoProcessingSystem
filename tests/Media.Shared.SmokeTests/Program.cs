using System.Text.Json;
using System.Text.Json.Serialization;
using Media.Shared.DTOs.Jobs;
using Media.Shared.DTOs.Videos;
using Media.Shared.Entities;
using Media.Shared.Enums;
using Media.Shared.Mappings;
using Media.Shared.Messages;

Console.WriteLine("========================================");
Console.WriteLine("   MEDIA.SHARED - SMOKE TESTS");
Console.WriteLine("========================================");

int passed = 0;
int failed = 0;

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true
};

jsonOptions.Converters.Add(
    new JsonStringEnumConverter(
        allowIntegerValues: false));

// ========================================
// GROUP 1: ENTITIES AND ENUMS (16 TESTS)
// ========================================

PrintSection("GROUP 1: ENTITIES AND ENUMS");

Check(
    "JobStatus contains 5 states",
    () => Enum.GetNames<JobStatus>().SequenceEqual(
        new[]
        {
            "Pending",
            "Queued",
            "Processing",
            "Completed",
            "Failed"
        }));

Check(
    "TaskType contains 3 task types",
    () => Enum.GetNames<TaskType>().SequenceEqual(
        new[]
        {
            "Thumbnail",
            "Metadata",
            "Transcode"
        }));

var video = new Video
{
    OriginalFileName = "sample.mp4",
    FilePath = "uploads/sample.mp4",
    ContentType = "video/mp4",
    FileSize = 10485760
};

Check(
    "Video ID is generated automatically",
    () => video.Id != Guid.Empty);

Check(
    "Video information is correct",
    () => video.OriginalFileName == "sample.mp4"
        && video.FilePath == "uploads/sample.mp4"
        && video.ContentType == "video/mp4"
        && video.FileSize == 10485760);

Check(
    "Video CreatedAt uses UTC",
    () => video.CreatedAt.Kind == DateTimeKind.Utc);

Check(
    "Video initially contains no jobs",
    () => video.Jobs.Count == 0);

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

Check(
    "Job IDs are unique and not empty",
    () => jobs.All(job => job.Id != Guid.Empty)
        && jobs.Select(job => job.Id)
            .Distinct().Count() == 3);

Check(
    "Default JobStatus is Pending",
    () => jobs.All(
        job => job.Status == JobStatus.Pending));

Check(
    "Default Progress is 0",
    () => jobs.All(job => job.Progress == 0));

Check(
    "Default RetryCount is 0",
    () => jobs.All(job => job.RetryCount == 0));

Check(
    "Unprocessed jobs have no results or lease",
    () => jobs.All(job =>
        job.ResultPath is null
        && job.ResultData is null
        && job.ErrorMessage is null
        && job.StartedAt is null
        && job.CompletedAt is null
        && job.ProcessingToken is null
        && job.LeaseExpiresAt is null));

Check(
    "Job timestamps use UTC",
    () => jobs.All(job =>
        job.CreatedAt.Kind == DateTimeKind.Utc
        && job.UpdatedAt.Kind == DateTimeKind.Utc));

foreach (var job in jobs)
{
    video.Jobs.Add(job);
}

Check(
    "All jobs reference the same VideoId",
    () => jobs.All(job => job.VideoId == video.Id));

Check(
    "Video contains exactly 3 jobs",
    () => video.Jobs.Count == 3
        && jobs.All(job => video.Jobs.Contains(job)));

Check(
    "Job navigation points to the correct video",
    () => jobs.All(
        job => ReferenceEquals(job.Video, video)));

Check(
    "Transcode parameters are stored correctly",
    () => transcodeJob.Parameters
        == "{\"resolution\":\"720p\"}");

// ========================================
// PREPARE DATA FOR DTO AND MAPPING TESTS
// ========================================

var baseTime = DateTime.UtcNow.AddMinutes(-10);

thumbnailJob.CreatedAt = baseTime;
metadataJob.CreatedAt = baseTime.AddMinutes(1);
transcodeJob.CreatedAt = baseTime.AddMinutes(2);

thumbnailJob.Status = JobStatus.Completed;
thumbnailJob.Progress = 100;
thumbnailJob.ResultPath =
    $"thumbnails/{thumbnailJob.Id}.jpg";

thumbnailJob.StartedAt = baseTime.AddSeconds(1);
thumbnailJob.CompletedAt = baseTime.AddSeconds(10);
thumbnailJob.UpdatedAt =
    thumbnailJob.CompletedAt.Value;

metadataJob.Status = JobStatus.Completed;
metadataJob.Progress = 100;
metadataJob.ResultData =
    "{\"width\":1920,\"height\":1080}";

metadataJob.StartedAt =
    metadataJob.CreatedAt.AddSeconds(1);

metadataJob.CompletedAt =
    metadataJob.CreatedAt.AddSeconds(5);

metadataJob.UpdatedAt =
    metadataJob.CompletedAt.Value;

transcodeJob.Status = JobStatus.Processing;
transcodeJob.Progress = 65;
transcodeJob.RetryCount = 1;
transcodeJob.StartedAt =
    transcodeJob.CreatedAt.AddSeconds(1);

transcodeJob.UpdatedAt =
    transcodeJob.CreatedAt.AddSeconds(20);

transcodeJob.ProcessingToken = Guid.NewGuid();
transcodeJob.LeaseExpiresAt =
    DateTime.UtcNow.AddSeconds(60);

// ========================================
// GROUP 2: VIDEO DTOS AND MAPPING (7 TESTS)
// ========================================

PrintSection("GROUP 2: VIDEO DTOS AND MAPPING");

Check(
    "VideoResponse preserves Video ID",
    () => video.ToResponse().Id == video.Id);

Check(
    "VideoResponse preserves file information",
    () =>
    {
        var response = video.ToResponse();

        return response.OriginalFileName
                == video.OriginalFileName
            && response.ContentType == video.ContentType
            && response.FileSize == video.FileSize;
    });

Check(
    "VideoResponse preserves creation time",
    () => video.ToResponse().CreatedAt
        == video.CreatedAt);

Check(
    "VideoDetailResponse preserves video information",
    () =>
    {
        var response = video.ToDetailResponse();

        return response.Id == video.Id
            && response.OriginalFileName
                == video.OriginalFileName
            && response.ContentType == video.ContentType
            && response.FileSize == video.FileSize
            && response.CreatedAt == video.CreatedAt;
    });

Check(
    "VideoDetailResponse contains 3 jobs",
    () => video.ToDetailResponse().Jobs.Count == 3);

Check(
    "VideoDetailResponse sorts newest jobs first",
    () => video.ToDetailResponse().Jobs
        .Select(job => job.Id)
        .SequenceEqual(
            new[]
            {
                transcodeJob.Id,
                metadataJob.Id,
                thumbnailJob.Id
            }));

Check(
    "Video without jobs returns an empty list",
    () => new Video()
        .ToDetailResponse().Jobs.Count == 0);

// ========================================
// GROUP 3: JOB REQUEST DTO (6 TESTS)
// ========================================

PrintSection("GROUP 3: JOB REQUEST DTO");

Check(
    "Missing TaskType remains null",
    () =>
    {
        var request =
            JsonSerializer.Deserialize<CreateJobRequest>(
                "{}",
                jsonOptions);

        return request is not null
            && request.TaskType is null;
    });

Check(
    "Missing Parameters remains null",
    () =>
    {
        var request =
            JsonSerializer.Deserialize<CreateJobRequest>(
                "{\"taskType\":\"Metadata\"}",
                jsonOptions);

        return request is not null
            && request.TaskType == TaskType.Metadata
            && request.Parameters is null;
    });

Check(
    "Thumbnail string enum is deserialized correctly",
    () =>
    {
        var request =
            JsonSerializer.Deserialize<CreateJobRequest>(
                "{\"taskType\":\"Thumbnail\"}",
                jsonOptions);

        return request?.TaskType == TaskType.Thumbnail;
    });

Check(
    "Transcode parameters contain resolution",
    () =>
    {
        var request =
            JsonSerializer.Deserialize<CreateJobRequest>(
                """
                {
                    "taskType": "Transcode",
                    "parameters": {
                        "resolution": "720p"
                    }
                }
                """,
                jsonOptions);

        return request?.TaskType == TaskType.Transcode
            && request.Parameters.HasValue
            && request.Parameters.Value
                .GetProperty("resolution")
                .GetString() == "720p";
    });

Check(
    "Unknown task type is rejected",
    () => Throws<JsonException>(() =>
        JsonSerializer.Deserialize<CreateJobRequest>(
            "{\"taskType\":\"InvalidTask\"}",
            jsonOptions)));

Check(
    "Numeric task type is rejected",
    () => Throws<JsonException>(() =>
        JsonSerializer.Deserialize<CreateJobRequest>(
            "{\"taskType\":0}",
            jsonOptions)));

// ========================================
// GROUP 4: JOB RESPONSE AND MAPPING
// (12 TESTS)
// ========================================

PrintSection("GROUP 4: JOB RESPONSE AND MAPPING");

Check(
    "JobResponse preserves identifiers",
    () =>
    {
        var response = transcodeJob.ToResponse();

        return response.Id == transcodeJob.Id
            && response.VideoId == video.Id;
    });

Check(
    "JobResponse preserves task and status",
    () =>
    {
        var response = transcodeJob.ToResponse();

        return response.TaskType == TaskType.Transcode
            && response.Status == JobStatus.Processing;
    });

Check(
    "JobResponse preserves progress and retry count",
    () =>
    {
        var response = transcodeJob.ToResponse();

        return response.Progress == 65
            && response.RetryCount == 1;
    });

Check(
    "JobResponse preserves timestamps",
    () =>
    {
        var response = thumbnailJob.ToResponse();

        return response.CreatedAt == thumbnailJob.CreatedAt
            && response.StartedAt == thumbnailJob.StartedAt
            && response.CompletedAt
                == thumbnailJob.CompletedAt
            && response.UpdatedAt == thumbnailJob.UpdatedAt;
    });

Check(
    "Parameters are mapped to a valid JsonElement",
    () =>
    {
        var response = transcodeJob.ToResponse();

        return response.Parameters.HasValue
            && response.Parameters.Value.ValueKind
                == JsonValueKind.Object
            && response.Parameters.Value
                .GetProperty("resolution")
                .GetString() == "720p";
    });

Check(
    "ResultData remains accessible after mapping",
    () =>
    {
        var response = metadataJob.ToResponse();

        return response.ResultData.HasValue
            && response.ResultData.Value
                .GetProperty("width").GetInt32() == 1920
            && response.ResultData.Value
                .GetProperty("height").GetInt32() == 1080;
    });

Check(
    "Completed job with a result path returns URL",
    () => thumbnailJob.ToResponse().ResultUrl
        == $"/jobs/{thumbnailJob.Id}/result");

Check(
    "Completed job without a result path returns null URL",
    () => metadataJob.ToResponse().ResultUrl is null);

Check(
    "Non-completed jobs never expose a result URL",
    () => Enum.GetValues<JobStatus>()
        .Where(status => status != JobStatus.Completed)
        .All(status =>
        {
            var job = new Job
            {
                Status = status,
                ResultPath = "outputs/internal.mp4"
            };

            return job.ToResponse().ResultUrl is null;
        }));

Check(
    "Failed job returns a safe error message",
    () =>
    {
        var job = new Job
        {
            Status = JobStatus.Failed,
            ErrorMessage =
                "FFmpeg failed at /data/uploads/sample.mp4"
        };

        return job.ToResponse().ErrorMessage
            == "Video processing failed.";
    });

Check(
    "Non-failed jobs do not expose error messages",
    () => Enum.GetValues<JobStatus>()
        .Where(status => status != JobStatus.Failed)
        .All(status =>
        {
            var job = new Job
            {
                Status = status,
                ErrorMessage = "Internal error"
            };

            return job.ToResponse().ErrorMessage is null;
        }));

Check(
    "Null and blank JSON map to null; invalid JSON throws",
    () =>
    {
        var job = new Job
        {
            Parameters = null,
            ResultData = " "
        };

        var response = job.ToResponse();

        if (response.Parameters is not null
            || response.ResultData is not null)
        {
            return false;
        }

        job.Parameters = "{invalid-json";

        return Throws<JsonException>(
            () => job.ToResponse());
    });

// ========================================
// GROUP 5: JOB MESSAGE (4 TESTS)
// ========================================

PrintSection("GROUP 5: JOB MESSAGE");

var message = new JobMessage
{
    JobId = thumbnailJob.Id
};

Check(
    "JobMessage preserves the original Job ID",
    () => message.JobId == thumbnailJob.Id);

Check(
    "JobMessage serializes only jobId",
    () =>
    {
        string json = JsonSerializer.Serialize(
            message,
            jsonOptions);

        using var document = JsonDocument.Parse(json);

        return document.RootElement
                .EnumerateObject().Count() == 1
            && document.RootElement
                .GetProperty("jobId").GetGuid()
                == thumbnailJob.Id;
    });

Check(
    "JobMessage UTF-8 round trip preserves Job ID",
    () =>
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(
            message,
            jsonOptions);

        var receivedMessage =
            JsonSerializer.Deserialize<JobMessage>(
                body,
                jsonOptions);

        return receivedMessage?.JobId == message.JobId;
    });

Check(
    "Missing Job ID can be detected",
    () =>
    {
        var receivedMessage =
            JsonSerializer.Deserialize<JobMessage>(
                "{}",
                jsonOptions);

        return receivedMessage is not null
            && receivedMessage.JobId == Guid.Empty;
    });

// ========================================
// GROUP 6: JSON RESPONSE AND SECURITY
// (5 TESTS)
// ========================================

PrintSection("GROUP 6: JSON RESPONSE AND SECURITY");

Check(
    "VideoResponse JSON excludes internal file path",
    () =>
    {
        string json = JsonSerializer.Serialize(
            video.ToResponse(),
            jsonOptions);

        using var document = JsonDocument.Parse(json);

        return !document.RootElement
                .TryGetProperty("filePath", out _)
            && !document.RootElement
                .TryGetProperty("jobs", out _);
    });

Check(
    "JobResponse JSON excludes internal properties",
    () =>
    {
        string json = JsonSerializer.Serialize(
            transcodeJob.ToResponse(),
            jsonOptions);

        using var document = JsonDocument.Parse(json);

        var root = document.RootElement;

        return !root.TryGetProperty("resultPath", out _)
            && !root.TryGetProperty("processingToken", out _)
            && !root.TryGetProperty("leaseExpiresAt", out _)
            && !root.TryGetProperty("video", out _);
    });

Check(
    "JobResponse JSON uses string enums",
    () =>
    {
        string json = JsonSerializer.Serialize(
            transcodeJob.ToResponse(),
            jsonOptions);

        using var document = JsonDocument.Parse(json);

        return document.RootElement
                .GetProperty("taskType").GetString()
                == "Transcode"
            && document.RootElement
                .GetProperty("status").GetString()
                == "Processing";
    });

Check(
    "Parameters and ResultData serialize as JSON objects",
    () =>
    {
        string transcodeJson = JsonSerializer.Serialize(
            transcodeJob.ToResponse(),
            jsonOptions);

        string metadataJson = JsonSerializer.Serialize(
            metadataJob.ToResponse(),
            jsonOptions);

        using var transcodeDocument =
            JsonDocument.Parse(transcodeJson);

        using var metadataDocument =
            JsonDocument.Parse(metadataJson);

        return transcodeDocument.RootElement
                .GetProperty("parameters").ValueKind
                == JsonValueKind.Object
            && metadataDocument.RootElement
                .GetProperty("resultData").ValueKind
                == JsonValueKind.Object;
    });

Check(
    "VideoDetailResponse serializes without circular references",
    () =>
    {
        string json = JsonSerializer.Serialize(
            video.ToDetailResponse(),
            jsonOptions);

        using var document = JsonDocument.Parse(json);

        var root = document.RootElement;
        var jobArray = root.GetProperty("jobs");

        return !root.TryGetProperty("filePath", out _)
            && jobArray.ValueKind == JsonValueKind.Array
            && jobArray.GetArrayLength() == 3
            && jobArray.EnumerateArray().All(job =>
                !job.TryGetProperty("video", out _)
                && job.GetProperty("videoId").GetGuid()
                    == video.Id);
    });

// ========================================
// TEST SUMMARY
// ========================================

Console.WriteLine();
Console.WriteLine("========================================");
Console.WriteLine($"Total tests: {passed + failed}");
Console.WriteLine($"Passed: {passed}");
Console.WriteLine($"Failed: {failed}");
Console.WriteLine("========================================");

if (failed == 0)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("ALL TESTS PASSED!");
}
else
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("SOME TESTS FAILED!");
}

Console.ResetColor();

return failed == 0 ? 0 : 1;

// ========================================
// HELPER METHODS
// ========================================

void PrintSection(string title)
{
    Console.WriteLine();
    Console.WriteLine("----------------------------------------");
    Console.WriteLine(title);
    Console.WriteLine("----------------------------------------");
}

void Check(string name, Func<bool> test)
{
    try
    {
        if (test())
        {
            passed++;

            Console.ForegroundColor =
                ConsoleColor.Green;

            Console.WriteLine($"[PASS] {name}");
        }
        else
        {
            failed++;

            Console.ForegroundColor =
                ConsoleColor.Red;

            Console.WriteLine($"[FAIL] {name}");
        }
    }
    catch (Exception exception)
    {
        failed++;

        Console.ForegroundColor = ConsoleColor.Red;

        Console.WriteLine(
            $"[FAIL] {name}: "
            + $"{exception.GetType().Name} - "
            + exception.Message);
    }
    finally
    {
        Console.ResetColor();
    }
}

bool Throws<TException>(Action action)
    where TException : Exception
{
    try
    {
        action();
        return false;
    }
    catch (TException)
    {
        return true;
    }
}
