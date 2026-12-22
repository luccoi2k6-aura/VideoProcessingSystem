using System.Text.Json;
using Media.Shared.Enums;

namespace Media.Shared.DTOs.Jobs;

/// <summary>
/// Represents a request to create a video processing job.
/// </summary>
public sealed record CreateJobRequest
{
    /// <summary>
    /// Gets the requested video processing task type.
    /// </summary>
    public TaskType? TaskType { get; init; }

    /// <summary>
    /// Gets the optional processing parameters in JSON format.
    /// </summary>
    public JsonElement? Parameters { get; init; }
}
