using Media.Shared.DTOs.Jobs;

namespace Media.Shared.DTOs.Videos;

/// <summary>
/// Represents the detailed information of an uploaded video.
/// </summary>
public sealed record VideoDetailResponse
{
    /// <summary>
    /// Gets the unique identifier of the video.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Gets the original uploaded file name.
    /// </summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the MIME content type of the video.
    /// </summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>
    /// Gets the file size in bytes.
    /// </summary>
    public long FileSize { get; init; }

    /// <summary>
    /// Gets the creation time in UTC.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// Gets the processing jobs associated with this video.
    /// </summary>
    public IReadOnlyList<JobResponse> Jobs { get; init; }
        = Array.Empty<JobResponse>();
}
