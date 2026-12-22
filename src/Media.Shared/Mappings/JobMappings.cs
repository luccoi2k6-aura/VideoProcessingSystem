using System.Text.Json;
using Media.Shared.DTOs.Jobs;
using Media.Shared.Entities;
using Media.Shared.Enums;

namespace Media.Shared.Mappings;

/// <summary>
/// Provides mapping methods for video processing jobs.
/// </summary>
public static class JobMappings
{
    /// <summary>
    /// Converts a Job entity to a JobResponse DTO.
    /// </summary>
    public static JobResponse ToResponse(this Job job)
    {
        ArgumentNullException.ThrowIfNull(job);

        return new JobResponse
        {
            Id = job.Id,
            VideoId = job.VideoId,
            TaskType = job.TaskType,
            Status = job.Status,
            Progress = job.Progress,
            Parameters = ParseJson(job.Parameters),
            ResultUrl = BuildResultUrl(job),
            ResultData = ParseJson(job.ResultData),
            ErrorMessage = GetSafeErrorMessage(job),
            CreatedAt = job.CreatedAt,
            StartedAt = job.StartedAt,
            CompletedAt = job.CompletedAt,
            UpdatedAt = job.UpdatedAt,
            RetryCount = job.RetryCount
        };
    }

    /// <summary>
    /// Converts a JSON string to a detached JsonElement.
    /// </summary>
    private static JsonElement? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);

        return document.RootElement.Clone();
    }

    /// <summary>
    /// Builds the public URL for a completed job result.
    /// </summary>
    private static string? BuildResultUrl(Job job)
    {
        if (job.Status != JobStatus.Completed ||
            string.IsNullOrWhiteSpace(job.ResultPath))
        {
            return null;
        }

        return $"/jobs/{job.Id}/result";
    }

    /// <summary>
    /// Returns a safe error message for the client.
    /// </summary>
    private static string? GetSafeErrorMessage(Job job)
    {
        if (job.Status != JobStatus.Failed)
        {
            return null;
        }

        return "Video processing failed.";
    }
}
