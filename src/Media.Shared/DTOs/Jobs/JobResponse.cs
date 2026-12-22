using System.Text.Json;
using Media.Shared.Enums;

namespace Media.Shared.DTOs.Jobs;

/// <summary>
/// Represents the status and result of a video processing job.
/// </summary>
public sealed record JobResponse
{
    /// <summary>
    /// Gets the unique identifier of the job.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Gets the identifier of the associated video.
    /// </summary>
    public Guid VideoId { get; init; }

    /// <summary>
    /// Gets the type of video processing task.
    /// </summary>
    public TaskType TaskType { get; init; }

    /// <summary>
    /// Gets the current processing status.
    /// </summary>
    public JobStatus Status { get; init; }

    /// <summary>
    /// Gets the processing progress from 0 to 100.
    /// </summary>
    public int Progress { get; init; }

    /// <summary>
    /// Gets the processing parameters in JSON format.
    /// </summary>
    public JsonElement? Parameters { get; init; }

    /// <summary>
    /// Gets the URL for accessing the result file.
    /// </summary>
    public string? ResultUrl { get; init; }

    /// <summary>
    /// Gets the processing result in JSON format.
    /// </summary>
    public JsonElement? ResultData { get; init; }

    /// <summary>
    /// Gets the user-facing error message if processing fails.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Gets the job creation time in UTC.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// Gets the processing start time in UTC.
    /// </summary>
    public DateTime? StartedAt { get; init; }

    /// <summary>
    /// Gets the job completion time in UTC.
    /// </summary>
    public DateTime? CompletedAt { get; init; }

    /// <summary>
    /// Gets the last update time in UTC.
    /// </summary>
    public DateTime UpdatedAt { get; init; }

    /// <summary>
    /// Gets the number of processing retries.
    /// </summary>
    public int RetryCount { get; init; }
}
