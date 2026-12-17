using Media.Shared.Enums;

namespace Media.Shared.Entities;

/// <summary>
/// Represents an asynchronous video processing job.
/// </summary>
public class Job
{
    /// <summary>
    /// Gets or sets the unique identifier of the job.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the identifier of the associated video.
    /// </summary>
    public Guid VideoId { get; set; }

    /// <summary>
    /// Gets or sets the type of video processing task.
    /// </summary>
    public TaskType TaskType { get; set; }

    /// <summary>
    /// Gets or sets the current processing status.
    /// </summary>
    public JobStatus Status { get; set; } = JobStatus.Pending;

    /// <summary>
    /// Gets or sets the processing progress from 0 to 100.
    /// </summary>
    public int Progress { get; set; } = 0;

    /// <summary>
    /// Gets or sets the processing parameters in JSON format.
    /// </summary>
    public string? Parameters { get; set; }

    /// <summary>
    /// Gets or sets the relative path of the result file.
    /// </summary>
    public string? ResultPath { get; set; }

    /// <summary>
    /// Gets or sets the processing result in JSON format.
    /// </summary>
    public string? ResultData { get; set; }

    /// <summary>
    /// Gets or sets the error message if processing fails.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the job creation time in UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the processing start time in UTC.
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// Gets or sets the job completion time in UTC.
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Gets or sets the last update time in UTC.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the number of processing retries.
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Gets or sets the token identifying the current processing attempt.
    /// </summary>
    public Guid? ProcessingToken { get; set; }

    /// <summary>
    /// Gets or sets the processing lease expiration time in UTC.
    /// </summary>
    public DateTime? LeaseExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the video associated with this job.
    /// </summary>
    public Video Video { get; set; } = null!;
}
